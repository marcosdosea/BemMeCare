using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using Service;

namespace Service.Tests;

[TestClass]
public class AgendamentoDeClientesServiceTests
{
    private BemMeCareContext contexto = null!;
    private IAgendamentoDeClientesService agendamentoService = null!;

    [TestInitialize]
    public void Inicializar()
    {
        var opcoes = new DbContextOptionsBuilder<BemMeCareContext>()
            .UseInMemoryDatabase($"BemMeCare_{Guid.NewGuid()}")
            .Options;

        contexto = new BemMeCareContext(opcoes);
        contexto.Pessoas.AddRange(CriarPessoa(1), CriarPessoa(5), CriarPessoa(20), CriarPessoa(21));
        contexto.Profissionals.Add(new Profissional
        {
            IdPessoa = 1,
            IdEstabelecimento = 1,
            EstaAtivo = 1
        });
        contexto.Horarios.AddRange(
            CriarHorario("Segunda-feira"),
            CriarHorario("Terça-feira"),
            CriarHorario("Quarta-feira"),
            CriarHorario("Quinta-feira"),
            CriarHorario("Sexta-feira"),
            CriarHorario("Sábado"),
            CriarHorario("Domingo"));
        contexto.Servicoprofissionals.AddRange(
            CriarServicoProfissional(10, 100m, 30, 20, "TODO_AGENDAMENTO"),
            CriarServicoProfissional(11, 50m, 15, 50, "PRIMEIRO_AGENDAMENTO"));
        contexto.SaveChanges();

        agendamentoService = new AgendamentoDeClientesService(contexto);
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void GetHorariosDisponiveis_QuandoExisteExpediente_DeveRetornarSomenteHorariosLivres()
    {
        var data = new DateTime(2026, 12, 1);
        var agendamentoExistente = CriarAgendamento(data.AddHours(10));
        agendamentoExistente.DuracaoMinutos = 30;
        agendamentoExistente.DataHoraFimAtendimento = data.AddHours(10).AddMinutes(30);
        contexto.Agendamentos.Add(agendamentoExistente);
        contexto.SaveChanges();

        var horarios = agendamentoService
            .GetHorariosDisponiveis(1, 10, data, 1)
            .ToList();

        Assert.IsFalse(horarios.Any(item => item.Horario == data.AddHours(10)));
        Assert.IsTrue(horarios.Any(item => item.Horario == data.AddHours(10).AddMinutes(30)));
    }

    [TestMethod]
    public void Create_QuandoDadosSaoValidos_DeveCalcularPrecoFinal()
    {
        var dataHora = new DateTime(2026, 12, 1, 10, 0, 0);
        var agendamento = CriarAgendamento(dataHora);

        var id = agendamentoService.Create(agendamento, [10, 11]);

        var agendamentoCriado = contexto.Agendamentos
            .Single(item => item.Id == id);
        Assert.AreEqual(150m, agendamentoCriado.PrecoFinal);
    }

    [TestMethod]
    public void Create_QuandoDadosSaoValidos_DeveCalcularDuracaoEFim()
    {
        var dataHora = new DateTime(2026, 12, 1, 10, 0, 0);
        var agendamento = CriarAgendamento(dataHora);

        var id = agendamentoService.Create(agendamento, [10, 11]);

        var agendamentoCriado = contexto.Agendamentos
            .Single(item => item.Id == id);
        Assert.AreEqual(
            (45u, dataHora.AddMinutes(45)),
            (agendamentoCriado.DuracaoMinutos, agendamentoCriado.DataHoraFimAtendimento));
    }

    [TestMethod]
    public void Create_QuandoDadosSaoValidos_DeveDefinirStatusIniciais()
    {
        var agendamento = CriarAgendamento(new DateTime(2026, 12, 1, 10, 0, 0));

        agendamentoService.Create(agendamento, [10, 11]);

        Assert.AreEqual(
            ("PE", "MA", 0m),
            (agendamento.StatusAgendamento, agendamento.StatusPagamento, agendamento.ValorPagoSinal));
    }

    [TestMethod]
    public void Create_QuandoDadosSaoValidos_DeveRegistrarPrecoCobradoDosServicos()
    {
        var agendamento = CriarAgendamento(new DateTime(2026, 12, 1, 10, 0, 0));

        var id = agendamentoService.Create(agendamento, [10, 11]);

        var servicosDoAgendamento = contexto.Agendamentoservicos
            .Where(item => item.IdAgendamento == id)
            .ToList();
        CollectionAssert.AreEqual(
            new[] { 100m, 50m },
            servicosDoAgendamento
                .OrderBy(item => item.IdServico)
                .Select(item => item.PrecoCobrado)
                .ToArray());
    }

    [TestMethod]
    public void Create_QuandoServicoNaoPertenceAoProfissional_DeveFalharSemSalvar()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.Create(agendamento, [999]));

        Assert.IsFalse(contexto.Agendamentos.Any());
    }

    [TestMethod]
    public void Create_QuandoNenhumServicoFoiSelecionado_DeveFalhar()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.Create(agendamento, []));
    }

    [TestMethod]
    public void Create_QuandoProfissionalEstaInativo_DeveFalhar()
    {
        contexto.Profissionals.Single().EstaAtivo = 0;
        contexto.SaveChanges();
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.Create(agendamento, [10]));
    }

    [TestMethod]
    public void Create_QuandoHorarioSobrepoeOutroAgendamento_DeveFalharSemSalvar()
    {
        var dataHora = new DateTime(2026, 12, 1, 10, 15, 0);
        var existente = CriarAgendamento(dataHora);
        existente.DuracaoMinutos = 30;
        existente.DataHoraFimAtendimento = dataHora.AddMinutes(30);
        contexto.Agendamentos.Add(existente);
        contexto.SaveChanges();
        var novoAgendamento = CriarAgendamento(dataHora.AddMinutes(-15));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.Create(novoAgendamento, [10]));
        Assert.AreEqual(1, contexto.Agendamentos.Count());
    }

    [TestMethod]
    public void Create_QuandoHorarioAdjacenteAOutroAgendamento_DevePermitirCriacao()
    {
        var dataHora = new DateTime(2026, 12, 1, 10, 45, 0);
        var existente = CriarAgendamento(dataHora);
        existente.DuracaoMinutos = 30;
        existente.DataHoraFimAtendimento = dataHora.AddMinutes(30);
        contexto.Agendamentos.Add(existente);
        contexto.SaveChanges();
        var novoAgendamento = CriarAgendamento(dataHora.AddMinutes(-45));

        agendamentoService.Create(novoAgendamento, [10, 11]);

        Assert.AreEqual(2, contexto.Agendamentos.Count());
    }

    [TestMethod]
    public void Create_QuandoHorarioAnteriorEstaCancelado_DevePermitirCriacao()
    {
        var dataHora = new DateTime(2026, 12, 1, 10, 15, 0);
        var existente = CriarAgendamento(dataHora);
        existente.DuracaoMinutos = 30;
        existente.DataHoraFimAtendimento = dataHora.AddMinutes(30);
        existente.StatusAgendamento = "CA";
        existente.StatusPagamento = "CA";
        contexto.Agendamentos.Add(existente);
        contexto.SaveChanges();
        var novoAgendamento = CriarAgendamento(dataHora.AddMinutes(-15));

        agendamentoService.Create(novoAgendamento, [10]);

        Assert.AreEqual(2, contexto.Agendamentos.Count());
    }

    [TestMethod]
    public void Create_QuandoHorarioEstaForaDoExpediente_DeveFalharSemSalvar()
    {
        var agendamento = CriarAgendamento(new DateTime(2026, 12, 1, 7, 30, 0));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.Create(agendamento, [10]));
        Assert.AreEqual(0, contexto.Agendamentos.Count());
    }

    [TestMethod]
    public void GetByData_QuandoInformadoProfissional_DeveFiltrarPorDiaEstabelecimentoEProfissional()
    {
        var data = new DateTime(2026, 12, 1, 9, 0, 0);
        var doDia = CriarAgendamento(data);
        doDia.IdPessoaCliente = 20;
        var outroProfissional = CriarAgendamento(data.AddHours(1));
        outroProfissional.IdProfissional = 2;
        var outroDia = CriarAgendamento(data.AddDays(1));
        outroDia.IdPessoaCliente = 21;
        contexto.Agendamentos.AddRange(doDia, outroProfissional, outroDia);
        contexto.SaveChanges();

        var resultado = agendamentoService.GetByData(data, 1, 1).ToList();

        CollectionAssert.AreEqual(new[] { doDia.Id }, resultado.Select(item => item.Id).ToArray());
    }

    [TestMethod]
    public void GetByPeriodo_DeveIncluirDataInicialEExcluirDataFinal()
    {
        var inicio = new DateTime(2026, 12, 1);
        var noInicio = CriarAgendamento(inicio);
        noInicio.IdPessoaCliente = 20;
        var antesDoFim = CriarAgendamento(new DateTime(2026, 12, 2, 23, 59, 0));
        antesDoFim.IdPessoaCliente = 21;
        var noFim = CriarAgendamento(new DateTime(2026, 12, 3));
        noFim.IdPessoaCliente = 5;
        var deOutroEstabelecimento = CriarAgendamento(new DateTime(2026, 12, 2, 10, 0, 0));
        deOutroEstabelecimento.IdEstabelecimento = 2;
        deOutroEstabelecimento.IdPessoaCliente = 1;
        contexto.Agendamentos.AddRange(noInicio, antesDoFim, noFim, deOutroEstabelecimento);
        contexto.SaveChanges();

        var resultado = agendamentoService.GetByPeriodo(
            inicio,
            new DateTime(2026, 12, 3),
            1);

        CollectionAssert.AreEquivalent(
            new[] { noInicio.Id, antesDoFim.Id },
            resultado.Select(item => item.Id).ToArray());
    }

    [TestMethod]
    public void GetByPeriodo_QuandoDataFinalNaoEhPosterior_DeveFalhar()
    {
        var data = new DateTime(2026, 12, 1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => agendamentoService.GetByPeriodo(data, data, 1));
    }

    [TestMethod]
    public void Cancel_QuandoAgendamentoExiste_DeveAtualizarOsStatus()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        agendamento.StatusAgendamento = "PE";
        agendamento.StatusPagamento = "MA";
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        agendamentoService.Cancel(agendamento.Id, 1);

        CollectionAssert.AreEqual(
            new[] { "CA", "CA" },
            new[] { agendamento.StatusAgendamento, agendamento.StatusPagamento });
    }

    [TestMethod]
    public void Cancel_QuandoAgendamentoExiste_DevePreservarAgendamentoEServicos()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        agendamento.ValorPagoSinal = 20m;
        agendamento.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdServico = 10,
            PrecoCobrado = 100m
        });
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        agendamentoService.Cancel(agendamento.Id, 1);

        var agendamentoCancelado = contexto.Agendamentos
            .Include(item => item.Agendamentoservicos)
            .Single(item => item.Id == agendamento.Id);
        Assert.AreEqual(
            ("CA", 20m, 1),
            (
                agendamentoCancelado.StatusAgendamento,
                agendamentoCancelado.ValorPagoSinal,
                agendamentoCancelado.Agendamentoservicos.Count));
    }

    [TestMethod]
    public void Cancel_QuandoAgendamentoPertenceAOutroEstabelecimento_NaoDeveAlterarStatus()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        agendamentoService.Cancel(agendamento.Id, 2);

        Assert.AreEqual("PE", agendamento.StatusAgendamento);
    }

    [TestMethod]
    public void Cancel_QuandoAgendamentoEstaConcluido_DeveFalhar()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(-1));
        agendamento.StatusAgendamento = "CO";
        agendamento.StatusPagamento = "FI";
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.Cancel(agendamento.Id, 1));
    }

    [TestMethod]
    public void ConfirmarSinal_QuandoPoliticaEhTodoAgendamento_DeveRegistrarValorESinalPago()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        agendamento.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdServico = 10,
            PrecoCobrado = 100m
        });
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        agendamentoService.ConfirmarSinal(agendamento.Id, 1);

        Assert.AreEqual(
            (20m, "SP", "MA"),
            (agendamento.ValorPagoSinal, agendamento.StatusAgendamento, agendamento.StatusPagamento));
    }

    [TestMethod]
    public void ConfirmarSinal_QuandoPrecoDoServicoMudou_DeveUsarPrecoRegistradoNoAgendamento()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        agendamento.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdServico = 10,
            PrecoCobrado = 100m
        });
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();
        contexto.Servicoprofissionals.Single(item => item.IdServico == 10).Preco = 200m;
        contexto.SaveChanges();

        agendamentoService.ConfirmarSinal(agendamento.Id, 1);

        Assert.AreEqual(20m, agendamento.ValorPagoSinal);
    }

    [TestMethod]
    public void ConfirmarSinal_QuandoAgendamentoEstaCancelado_DeveFalhar()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        agendamento.StatusAgendamento = "CA";
        agendamento.StatusPagamento = "CA";
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.ConfirmarSinal(agendamento.Id, 1));
    }

    [TestMethod]
    public void ConfirmarSinal_QuandoAgendamentoJaTemSinalPago_DeveFalhar()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(1));
        agendamento.StatusAgendamento = "SP";
        agendamento.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdServico = 10,
            PrecoCobrado = 100m
        });
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.ConfirmarSinal(agendamento.Id, 1));
    }

    [TestMethod]
    public void ConfirmarSinal_QuandoAgendamentoEstaConcluido_DeveFalhar()
    {
        var agendamento = CriarAgendamento(DateTime.Today.AddDays(-1));
        agendamento.StatusAgendamento = "CO";
        agendamento.StatusPagamento = "FI";
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.ConfirmarSinal(agendamento.Id, 1));
    }

    [TestMethod]
    public void ConfirmarSinal_QuandoEhSegundoAgendamentoDeServicoComPoliticaPrimeiro_DeveRejeitar()
    {
        var anterior = CriarAgendamento(DateTime.Today.AddDays(-2));
        anterior.IdPessoaCliente = 5;
        anterior.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdServico = 11,
            PrecoCobrado = 50m
        });
        var atual = CriarAgendamento(DateTime.Today.AddDays(1));
        atual.IdPessoaCliente = 5;
        atual.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdServico = 11,
            PrecoCobrado = 50m
        });
        contexto.Agendamentos.AddRange(anterior, atual);
        contexto.SaveChanges();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => agendamentoService.ConfirmarSinal(atual.Id, 1));
        Assert.AreEqual(0m, atual.ValorPagoSinal);
        Assert.AreEqual("PE", atual.StatusAgendamento);
    }

    private static Agendamento CriarAgendamento(DateTime dataHora)
    {
        return new Agendamento
        {
            DataHoraAtendimento = dataHora,
            DataHoraCriacao = DateTime.Now,
            IdPessoaCliente = 5,
            IdPessoaMarcou = 1,
            IdProfissional = 1,
            IdEstabelecimento = 1,
            StatusAgendamento = "PE",
            StatusPagamento = "MA"
        };
    }
    [TestMethod]
    public void GetHistoricoCliente_QuandoAgendamentoExiste_DeveRetornarDadosDoAtendimentoAtual()
    {
        var atual = AdicionarAgendamento(new DateTime(2026, 12, 10, 9, 0, 0), "SP", "Prefere máquina 2");
        AdicionarServicoAoAgendamento(atual, 10, "Corte");
        AdicionarServicoAoAgendamento(atual, 11, "Barba");

        var resultado = agendamentoService.GetHistoricoCliente(atual.Id, 1);

        Assert.IsNotNull(resultado);
        Assert.AreEqual(atual.Id, resultado.IdAgendamento);
        Assert.AreEqual(1u, resultado.IdProfissional);
        Assert.AreEqual("Pessoa 5", resultado.NomeCliente);
        Assert.AreEqual("Corte, Barba", resultado.NomesServicos);
        CollectionAssert.AreEquivalent(new uint[] { 10, 11 }, resultado.IdsServicos.ToArray());
        Assert.AreEqual(new DateTime(2026, 12, 10, 9, 0, 0), resultado.DataHoraAtendimento);
        Assert.AreEqual("Prefere máquina 2", resultado.Observacoes);
    }

    [TestMethod]
    public void GetHistoricoCliente_QuandoExistemAtendimentosConcluidos_DeveRetornarDataServicoEAnotacaoDoMaisRecenteParaOMaisAntigo()
    {
        var atual = AdicionarAgendamento(new DateTime(2026, 12, 10, 9, 0, 0), "SP");
        var antigo = AdicionarAgendamento(new DateTime(2026, 10, 8, 14, 0, 0), "CO", "Prefere pouco volume.");
        var recente = AdicionarAgendamento(new DateTime(2026, 11, 5, 10, 0, 0), "CO", "Gostou do corte.");
        AdicionarServicoAoAgendamento(recente, 10, "Corte");

        var historico = agendamentoService.GetHistoricoCliente(atual.Id, 1)!.Historico.ToList();

        Assert.AreEqual(2, historico.Count);
        Assert.AreEqual(recente.DataHoraAtendimento, historico[0].Data);
        Assert.AreEqual("Corte", historico[0].Servicos);
        Assert.AreEqual("Gostou do corte.", historico[0].Anotacao);
        Assert.AreEqual(antigo.DataHoraAtendimento, historico[1].Data);
        Assert.AreEqual("Prefere pouco volume.", historico[1].Anotacao);
    }

    [TestMethod]
    public void GetHistoricoCliente_DeveIgnorarAtendimentoAtualEAtendimentosNaoConcluidos()
    {
        var atual = AdicionarAgendamento(new DateTime(2026, 12, 10, 9, 0, 0), "PE");
        AdicionarAgendamento(new DateTime(2026, 12, 11, 9, 0, 0), "PE");
        AdicionarAgendamento(new DateTime(2026, 11, 20, 9, 0, 0), "CA");
        AdicionarAgendamento(new DateTime(2026, 11, 25, 9, 0, 0), "SP");
        var concluido = AdicionarAgendamento(new DateTime(2026, 11, 5, 10, 0, 0), "CO");

        var historico = agendamentoService.GetHistoricoCliente(atual.Id, 1)!.Historico;

        Assert.AreEqual(concluido.DataHoraAtendimento, historico.Single().Data);
    }

    [TestMethod]
    public void GetHistoricoCliente_DeveIgnorarAtendimentosDeOutroClienteOuDeOutroProfissional()
    {
        var atual = AdicionarAgendamento(new DateTime(2026, 12, 10, 9, 0, 0), "SP");
        AdicionarAgendamento(new DateTime(2026, 11, 1, 9, 0, 0), "CO", idPessoaCliente: 20);
        AdicionarAgendamento(new DateTime(2026, 11, 2, 9, 0, 0), "CO", idProfissional: 21);
        var doMesmoClienteEProfissional = AdicionarAgendamento(new DateTime(2026, 11, 3, 9, 0, 0), "CO");

        var historico = agendamentoService.GetHistoricoCliente(atual.Id, 1)!.Historico;

        Assert.AreEqual(doMesmoClienteEProfissional.DataHoraAtendimento, historico.Single().Data);
    }

    [TestMethod]
    public void GetHistoricoCliente_QuandoAgendamentoPertenceAOutroEstabelecimento_DeveRetornarNull()
    {
        var atual = AdicionarAgendamento(new DateTime(2026, 12, 10, 9, 0, 0), "SP");
        AdicionarAgendamento(new DateTime(2026, 11, 5, 10, 0, 0), "CO");

        var resultado = agendamentoService.GetHistoricoCliente(atual.Id, 2);

        Assert.IsNull(resultado);
    }

    [TestMethod]
    public void GetHistoricoCliente_QuandoAgendamentoNaoExiste_DeveRetornarNull()
    {
        AdicionarAgendamento(new DateTime(2026, 11, 5, 10, 0, 0), "CO");

        var resultado = agendamentoService.GetHistoricoCliente(999, 1);

        Assert.IsNull(resultado);
    }

    [TestMethod]
    [DataRow("PE")]
    [DataRow("SP")]
    public void InserirObservacao_QuandoAtendimentoEmAndamento_DeveGravarObservacaoSemEspacosNasPontas(string status)
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), status);

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 1, "  Cliente prefere máquina 2.  ");

        Assert.IsTrue(resultado);
        Assert.AreEqual("Cliente prefere máquina 2.", ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    public void InserirObservacao_QuandoJaExisteObservacao_DeveSubstituirTexto()
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), "PE", "Anotação anterior");

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 1, "Anotação corrigida");

        Assert.IsTrue(resultado);
        Assert.AreEqual("Anotação corrigida", ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void InserirObservacao_QuandoTextoEmBranco_DeveRetornarFalseSemAlterar(string texto)
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), "PE", "Anotação anterior");

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 1, texto);

        Assert.IsFalse(resultado);
        Assert.AreEqual("Anotação anterior", ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    public void InserirObservacao_QuandoTextoTemMaisDe100Caracteres_DeveRetornarFalseSemAlterar()
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), "PE");

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 1, new string('a', 101));

        Assert.IsFalse(resultado);
        Assert.IsNull(ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    public void InserirObservacao_QuandoTextoTemExatamente100Caracteres_DeveGravar()
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), "PE");
        var texto = new string('a', 100);

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 1, texto);

        Assert.IsTrue(resultado);
        Assert.AreEqual(texto, ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    [DataRow("CA")]
    [DataRow("CO")]
    public void InserirObservacao_QuandoAtendimentoCanceladoOuConcluido_DeveRetornarFalseSemAlterar(string status)
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), status, "Anotação anterior");

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 1, "Texto novo");

        Assert.IsFalse(resultado);
        Assert.AreEqual("Anotação anterior", ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    public void InserirObservacao_QuandoAgendamentoPertenceAOutroEstabelecimento_DeveRetornarFalseSemAlterar()
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), "PE");

        var resultado = agendamentoService.InserirObservacao(agendamento.Id, 2, "Texto novo");

        Assert.IsFalse(resultado);
        Assert.IsNull(ObterAgendamentoSalvo(agendamento.Id).Observacoes);
    }

    [TestMethod]
    [DataRow("PE")]
    [DataRow("SP")]
    public void ConcluirAgendamento_QuandoAtendimentoEmAndamento_DeveMarcarComoConcluidoSemAlterarFimEPagamento(string status)
    {
        var dataHora = DateTime.Today.AddHours(9);
        var agendamento = AdicionarAgendamento(dataHora, status);
        agendamento.DataHoraFimAtendimento = dataHora.AddMinutes(30);
        contexto.SaveChanges();

        var resultado = agendamentoService.ConcluirAgendamento(agendamento.Id, 1);

        var agendamentoSalvo = ObterAgendamentoSalvo(agendamento.Id);
        Assert.IsTrue(resultado);
        Assert.AreEqual(
            ("CO", "MA", dataHora.AddMinutes(30)),
            (
                agendamentoSalvo.StatusAgendamento,
                agendamentoSalvo.StatusPagamento,
                agendamentoSalvo.DataHoraFimAtendimento));
    }

    [TestMethod]
    [DataRow("CA")]
    [DataRow("CO")]
    public void ConcluirAgendamento_QuandoAtendimentoCanceladoOuConcluido_DeveRetornarFalseSemAlterar(string status)
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), status);

        var resultado = agendamentoService.ConcluirAgendamento(agendamento.Id, 1);

        Assert.IsFalse(resultado);
        Assert.AreEqual(status, ObterAgendamentoSalvo(agendamento.Id).StatusAgendamento);
    }

    [TestMethod]
    public void ConcluirAgendamento_QuandoAgendamentoPertenceAOutroEstabelecimento_DeveRetornarFalseSemAlterar()
    {
        var agendamento = AdicionarAgendamento(DateTime.Today.AddHours(9), "PE");

        var resultado = agendamentoService.ConcluirAgendamento(agendamento.Id, 2);

        Assert.IsFalse(resultado);
        Assert.AreEqual("PE", ObterAgendamentoSalvo(agendamento.Id).StatusAgendamento);
    }

    [TestMethod]
    public void ConcluirAgendamento_QuandoAgendamentoNaoExiste_DeveRetornarFalse()
    {
        var resultado = agendamentoService.ConcluirAgendamento(999, 1);

        Assert.IsFalse(resultado);
    }

    private Agendamento AdicionarAgendamento(
        DateTime dataHora,
        string statusAgendamento,
        string? observacoes = null,
        uint idPessoaCliente = 5,
        uint idProfissional = 1)
    {
        var agendamento = CriarAgendamento(dataHora);
        agendamento.StatusAgendamento = statusAgendamento;
        agendamento.Observacoes = observacoes;
        agendamento.IdPessoaCliente = idPessoaCliente;
        agendamento.IdProfissional = idProfissional;
        contexto.Agendamentos.Add(agendamento);
        contexto.SaveChanges();
        return agendamento;
    }

    private Agendamento ObterAgendamentoSalvo(uint id)
    {
        return contexto.Agendamentos
            .AsNoTracking()
            .Single(item => item.Id == id);
    }

    private void AdicionarServicoAoAgendamento(Agendamento agendamento, uint idServico, string nomeServico)
    {
        if (!contexto.Servicos.Any(servico => servico.Id == idServico))
        {
            contexto.Servicos.Add(new Servico
            {
                Id = idServico,
                Nome = nomeServico,
                IdCategoria = 1,
                IdEstabelecimento = 1
            });
        }

        contexto.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdAgendamento = agendamento.Id,
            IdServico = idServico,
            PrecoCobrado = 0m
        });
        contexto.SaveChanges();
    }


    private static Pessoa CriarPessoa(uint id)
    {
        return new Pessoa
        {
            Id = id,
            Nome = $"Pessoa {id}",
            Email = $"pessoa{id}@teste.com",
            Senha = "senha",
            Cpf = id.ToString().PadLeft(11, '0'),
            Telefone = id.ToString().PadLeft(11, '0'),
            DataDeNascimento = new DateTime(1990, 1, 1),
            Cor = string.Empty,
            Genero = string.Empty,
            Sexualidade = string.Empty,
            Cep = string.Empty,
            Rua = string.Empty,
            Bairro = string.Empty,
            Numero = string.Empty,
            Complemento = string.Empty,
            Cidade = string.Empty,
            Estado = string.Empty
        };
    }

    private static Horario CriarHorario(string diaSemana)
    {
        return new Horario
        {
            InicioTurno = new TimeSpan(8, 0, 0),
            FimTurno = new TimeSpan(20, 0, 0),
            InicioVigencia = new DateTime(2020, 1, 1),
            FimVigencia = null,
            DiaSemana = diaSemana,
            IdProfissional = 1,
            IdEstabelecimento = 1
        };
    }

    private static Servicoprofissional CriarServicoProfissional(
        uint idServico,
        decimal preco,
        uint duracao,
        float percentualSinal,
        string quandoPagarSinal)
    {
        return new Servicoprofissional
        {
            IdProfissional = 1,
            IdEstabelecimento = 1,
            IdServico = idServico,
            Preco = preco,
            Duracao = duracao,
            PercentualSinal = percentualSinal,
            QuandoPagarSinal = quandoPagarSinal,
            ExigeAnamnese = 0,
            FormAnamnese = string.Empty
        };
    }
}
