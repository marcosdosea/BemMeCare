using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using Service;

namespace Service.Tests;

[TestClass]
public class ResponderAnamneseServiceTests
{
    private BemMeCareContext contexto = null!;
    private IResponderAnamneseService responderAnamneseService = null!;

    [TestInitialize]
    public void Inicializar()
    {
        var opcoes = new DbContextOptionsBuilder<BemMeCareContext>()
            .UseInMemoryDatabase($"BemMeCare_{Guid.NewGuid()}")
            .Options;

        contexto = new BemMeCareContext(opcoes);
        contexto.Pessoas.AddRange(
            CriarPessoa(1),
            CriarPessoa(2),
            CriarPessoa(3),
            CriarPessoa(5),
            CriarPessoa(6));
        contexto.Profissionals.AddRange(
            CriarProfissional(1, 1),
            CriarProfissional(2, 1),
            CriarProfissional(1, 2),
            CriarProfissional(3, 1),
            CriarProfissional(1, 3));
        contexto.Servicos.AddRange(
            CriarServico(10, "Corte"),
            CriarServico(11, "Escova"),
            CriarServico(12, "Coloração"),
            CriarServico(13, "Massagem"));
        contexto.Servicoprofissionals.AddRange(
            CriarServicoProfissional(10, 1, "https://forms.gle/corte"),
            CriarServicoProfissional(10, 1, "https://forms.gle/outro-profissional", idProfissional: 2),
            CriarServicoProfissional(10, 1, "https://forms.gle/outro-estabelecimento", idEstabelecimento: 2),
            CriarServicoProfissional(11, 0, "https://forms.gle/escova"),
            CriarServicoProfissional(12, 1, "  "),
            CriarServicoProfissional(13, 1, "https://forms.gle/massagem"));
        var agendamentoComUmFormulario = CriarAgendamento(106, 5, 10);
        agendamentoComUmFormulario.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdAgendamento = 106,
            IdServico = 11
        });
        var agendamentoComDoisFormularios = CriarAgendamento(107, 5, 10);
        agendamentoComDoisFormularios.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdAgendamento = 107,
            IdServico = 13
        });
        contexto.Agendamentos.AddRange(
            CriarAgendamento(100, 5, 10),
            CriarAgendamento(101, 5, 11),
            CriarAgendamento(102, 5, 12),
            CriarAgendamento(103, 6, 10),
            CriarAgendamento(104, 5, 10, idProfissional: 3),
            CriarAgendamento(105, 5, 10, idEstabelecimento: 3),
            agendamentoComUmFormulario,
            agendamentoComDoisFormularios,
            CriarAgendamento(108, 5, 10, statusAgendamento: "CA"));
        contexto.SaveChanges();

        responderAnamneseService = new ResponderAnamneseService(contexto);
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void GetByAgendamento_QuandoFormularioEstaConfigurado_DeveRetornarFormularioDoServicoAgendado()
    {
        var formularios = responderAnamneseService.GetByAgendamento(100, 5, 1).ToList();

        var formulario = formularios.Single();
        Assert.AreEqual(10u, formulario.IdServico);
        Assert.AreEqual("Corte", formulario.NomeServico);
        Assert.AreEqual("Pessoa 1", formulario.NomeProfissional);
        Assert.AreEqual("https://forms.gle/corte", formulario.UrlFormulario);
    }

    [TestMethod]
    public void GetByAgendamento_QuandoServicoNaoExigeAnamnese_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(101, 5, 1);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoUrlNaoEstaPreenchido_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(102, 5, 1);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoAgendamentoNaoExiste_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(999, 5, 1);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoAgendamentoPertenceAOutroCliente_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(100, 6, 1);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoEstabelecimentoNaoCorresponde_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(100, 5, 2);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoProfissionalNaoPossuiServicoVinculado_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(104, 5, 1);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoEstabelecimentoDoAgendamentoNaoPossuiServicoVinculado_DeveRetornarColecaoVazia()
    {
        var formulario = responderAnamneseService.GetByAgendamento(105, 5, 3);

        Assert.AreEqual(0, formulario.Count());
    }

    [TestMethod]
    public void GetByAgendamento_QuandoUmDeVariosServicosExigeAnamnese_DeveRetornarSomenteEsseFormulario()
    {
        var formularios = responderAnamneseService.GetByAgendamento(106, 5, 1).ToList();

        var formulario = formularios.Single();
        Assert.AreEqual(10u, formulario.IdServico);
        Assert.AreEqual("https://forms.gle/corte", formulario.UrlFormulario);
    }

    [TestMethod]
    public void GetByAgendamento_QuandoVariosServicosExigemAnamnese_DeveRetornarTodosOsFormularios()
    {
        var formularios = responderAnamneseService.GetByAgendamento(107, 5, 1)
            .OrderBy(item => item.IdServico)
            .ToList();

        Assert.AreEqual(2, formularios.Count);
        Assert.AreEqual(10u, formularios[0].IdServico);
        Assert.AreEqual("https://forms.gle/corte", formularios[0].UrlFormulario);
        Assert.AreEqual(13u, formularios[1].IdServico);
        Assert.AreEqual("https://forms.gle/massagem", formularios[1].UrlFormulario);
    }

    [TestMethod]
    public void GetByAgendamento_QuandoAgendamentoEstaCancelado_DeveRetornarColecaoVazia()
    {
        var formularios = responderAnamneseService.GetByAgendamento(108, 5, 1);

        Assert.AreEqual(0, formularios.Count());
    }

    [TestMethod]
    public void GetIdsAgendamentosComAnamnese_QuandoHaVariasConfiguracoes_DeveRetornarSomenteAgendamentosElegiveis()
    {
        var ids = responderAnamneseService.GetIdsAgendamentosComAnamnese(
                [100, 102, 107, 108],
                5,
                1)
            .Order()
            .ToList();

        CollectionAssert.AreEqual(new uint[] { 100, 107 }, ids);
    }

    [TestMethod]
    public void GetIdsAgendamentosComAnamnese_QuandoClienteOuEstabelecimentoNaoCorresponde_DeveIgnorarAgendamento()
    {
        var ids = responderAnamneseService.GetIdsAgendamentosComAnamnese(
                [100, 103, 105],
                5,
                1)
            .ToList();

        CollectionAssert.AreEqual(new uint[] { 100 }, ids);
    }

    private static Agendamento CriarAgendamento(
        uint id,
        uint idPessoaCliente,
        uint idServico,
        uint idProfissional = 1,
        uint idEstabelecimento = 1,
        string statusAgendamento = "PE")
    {
        var agendamento = new Agendamento
        {
            Id = id,
            DataHoraAtendimento = new DateTime(2026, 12, 1, 10, 0, 0),
            DataHoraCriacao = new DateTime(2026, 11, 1),
            IdPessoaCliente = idPessoaCliente,
            IdPessoaMarcou = 1,
            IdProfissional = idProfissional,
            IdEstabelecimento = idEstabelecimento,
            StatusAgendamento = statusAgendamento,
            StatusPagamento = "MA"
        };

        agendamento.Agendamentoservicos.Add(new Agendamentoservico
        {
            IdAgendamento = id,
            IdServico = idServico
        });

        return agendamento;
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

    private static Profissional CriarProfissional(uint idPessoa, uint idEstabelecimento)
    {
        return new Profissional
        {
            IdPessoa = idPessoa,
            IdEstabelecimento = idEstabelecimento,
            EstaAtivo = 1
        };
    }

    private static Servico CriarServico(uint id, string nome)
    {
        return new Servico
        {
            Id = id,
            Nome = nome,
            IdCategoria = 1,
            IdEstabelecimento = 1
        };
    }

    private static Servicoprofissional CriarServicoProfissional(
        uint idServico,
        sbyte exigeAnamnese,
        string formAnamnese,
        uint idProfissional = 1,
        uint idEstabelecimento = 1)
    {
        return new Servicoprofissional
        {
            IdProfissional = idProfissional,
            IdEstabelecimento = idEstabelecimento,
            IdServico = idServico,
            ExigeAnamnese = exigeAnamnese,
            FormAnamnese = formAnamnese,
            Preco = 50m,
            PercentualSinal = 0f,
            QuandoPagarSinal = "PRIMEIRO_AGENDAMENTO",
            Duracao = 30
        };
    }
}
