using BemMeCareWeb.Controllers;
using BemMeCareWeb.Models;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Core.DTO;

namespace BemMeCareWebTests.Controllers;

[TestClass]
public class ExecutarProcedimentoControllerTests
{
    // Mesmo valor da constante provisória do controller.
    private const uint idEstabelecimentoEsperado = 1;
    private const uint idAgendamento = 10;
    private const uint idAgendamentoInexistente = 99;
    private const uint idProfissional = 2;

    private Mock<IAgendamentoDeClientesService> agendamentoServiceMock = null!;
    private Mock<IProfissionalService> profissionalServiceMock = null!;
    private ExecutarProcedimentoController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        agendamentoServiceMock = new Mock<IAgendamentoDeClientesService>();
        profissionalServiceMock = new Mock<IProfissionalService>();

        agendamentoServiceMock
            .Setup(service => service.Get(idAgendamento, idEstabelecimentoEsperado))
            .Returns(CriarAgendamento("Prefere máquina 2"));
        agendamentoServiceMock
            .Setup(service => service.Get(idAgendamentoInexistente, idEstabelecimentoEsperado))
            .Returns((Agendamento?)null);
        agendamentoServiceMock
            .Setup(service => service.GetHistoricoCliente(idAgendamento, idEstabelecimentoEsperado))
            .Returns(CriarExecutarProcedimentoDTO());
        profissionalServiceMock
            .Setup(service => service.GetServicoProfissional(idProfissional, idEstabelecimentoEsperado))
            .Returns([]);

        controller = new ExecutarProcedimentoController(
            agendamentoServiceMock.Object,
            profissionalServiceMock.Object);
        controller.TempData = new TempDataDictionary(
            new DefaultHttpContext(),
            Mock.Of<ITempDataProvider>());
    }

    [TestMethod]
    public void Atender_QuandoAgendamentoNaoExiste_DeveRetornarNotFound()
    {
        var resultado = controller.Atender(idAgendamentoInexistente);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
    }

    [TestMethod]
    public void Atender_QuandoAgendamentoExiste_DeveExibirDadosEAnotacaoJaRegistrada()
    {
        var resultado = controller.Atender(idAgendamento);

        var viewModel = Assert.IsInstanceOfType<ExecutarProcedimentoViewModel>(
            Assert.IsInstanceOfType<ViewResult>(resultado).Model);
        Assert.AreEqual(idAgendamento, viewModel.IdAgendamento);
        Assert.AreEqual("Fulaninho da Costa", viewModel.NomeCliente);
        Assert.AreEqual("Corte, Barba", viewModel.NomesServicos);
        Assert.AreEqual("Prefere máquina 2", viewModel.Anotacao);
    }

    [TestMethod]
    public void Atender_QuandoExisteHistorico_DeveExibirUmaLinhaPorAtendimento()
    {
        agendamentoServiceMock
            .Setup(service => service.GetHistoricoCliente(idAgendamento, idEstabelecimentoEsperado))
            .Returns(CriarExecutarProcedimentoDTO(
                new HistoricoAtendimentoDTO
                {
                    Data = new DateTime(2026, 11, 5, 10, 0, 0),
                    Servicos = "Corte, Barba",
                    Anotacao = "O cliente gostou do corte."
                },
                new HistoricoAtendimentoDTO
                {
                    Data = new DateTime(2026, 10, 8, 14, 0, 0),
                    Servicos = "Barba",
                    Anotacao = "Prefere pouco volume na barba."
                }));

        var viewModel = Assert.IsInstanceOfType<ExecutarProcedimentoViewModel>(
            Assert.IsInstanceOfType<ViewResult>(controller.Atender(idAgendamento)).Model);

        Assert.AreEqual(2, viewModel.Historico.Count);
        Assert.AreEqual(new DateTime(2026, 11, 5, 10, 0, 0), viewModel.Historico[0].Data);
        Assert.AreEqual("Corte, Barba", viewModel.Historico[0].Servicos);
        Assert.AreEqual("O cliente gostou do corte.", viewModel.Historico[0].Anotacao);
        Assert.AreEqual("Prefere pouco volume na barba.", viewModel.Historico[1].Anotacao);
    }

    [TestMethod]
    public void Atender_QuandoServicoExigeAnamnese_DeveExibirSomenteLinksDosServicosDoAgendamento()
    {
        profissionalServiceMock
            .Setup(service => service.GetServicoProfissional(idProfissional, idEstabelecimentoEsperado))
            .Returns(
            [
                CriarServicoProfissional(1, "Corte", 1, "https://forms.gle/corte"),
                CriarServicoProfissional(2, "Barba", 0, string.Empty),
                CriarServicoProfissional(3, "Sobrancelha", 1, "https://forms.gle/sobrancelha")
            ]);

        var viewModel = Assert.IsInstanceOfType<ExecutarProcedimentoViewModel>(
            Assert.IsInstanceOfType<ViewResult>(controller.Atender(idAgendamento)).Model);

        var anamnese = viewModel.Anamneses.Single();
        Assert.AreEqual("Corte", anamnese.NomeServico);
        Assert.AreEqual("https://forms.gle/corte", anamnese.Link);
    }

    [TestMethod]
    public void Registrar_QuandoAnotacaoValida_DeveInserirObservacaoERedirecionarParaAtender()
    {
        agendamentoServiceMock
            .Setup(service => service.InserirObservacao(idAgendamento, idEstabelecimentoEsperado, It.IsAny<string>()))
            .Returns(true);
        var viewModel = new ExecutarProcedimentoViewModel
        {
            IdAgendamento = idAgendamento,
            Anotacao = "Cliente prefere pouco volume na barba."
        };

        var resultado = controller.Registrar(viewModel);

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(ExecutarProcedimentoController.Atender), redirect.ActionName);
        Assert.AreEqual(idAgendamento, redirect.RouteValues!["id"]);
        Assert.AreEqual("Anotação registrada com sucesso.", controller.TempData["SuccessMessage"]);
        agendamentoServiceMock.Verify(
            service => service.InserirObservacao(
                idAgendamento,
                idEstabelecimentoEsperado,
                "Cliente prefere pouco volume na barba."),
            Times.Once);
    }

    [TestMethod]
    public void Registrar_QuandoAnotacaoEmBranco_DeveRetornarViewSemInserir()
    {
        controller.ModelState.AddModelError(
            nameof(ExecutarProcedimentoViewModel.Anotacao),
            "Registro está em branco");
        var viewModel = new ExecutarProcedimentoViewModel { IdAgendamento = idAgendamento, Anotacao = "" };

        var resultado = controller.Registrar(viewModel);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.AreEqual(nameof(ExecutarProcedimentoController.Atender), viewResult.ViewName);
        Assert.IsInstanceOfType<ExecutarProcedimentoViewModel>(viewResult.Model);
        agendamentoServiceMock.Verify(
            service => service.InserirObservacao(It.IsAny<uint>(), It.IsAny<uint>(), It.IsAny<string>()),
            Times.Never);
    }

    [TestMethod]
    public void Registrar_QuandoServiceRetornaFalse_DeveRetornarViewComErroEManterTextoDigitado()
    {
        agendamentoServiceMock
            .Setup(service => service.InserirObservacao(idAgendamento, idEstabelecimentoEsperado, It.IsAny<string>()))
            .Returns(false);
        var viewModel = new ExecutarProcedimentoViewModel { IdAgendamento = idAgendamento, Anotacao = "Texto novo" };

        var resultado = controller.Registrar(viewModel);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var model = Assert.IsInstanceOfType<ExecutarProcedimentoViewModel>(viewResult.Model);
        Assert.AreEqual(nameof(ExecutarProcedimentoController.Atender), viewResult.ViewName);
        Assert.AreEqual("Texto novo", model.Anotacao);
        Assert.IsFalse(controller.ModelState.IsValid);
        Assert.AreEqual(1, controller.ModelState[string.Empty]!.Errors.Count);
    }

    [TestMethod]
    public void Registrar_QuandoAgendamentoNaoExiste_DeveRetornarNotFound()
    {
        var resultado = controller.Registrar(new ExecutarProcedimentoViewModel
        {
            IdAgendamento = idAgendamentoInexistente,
            Anotacao = "Texto"
        });

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        agendamentoServiceMock.Verify(
            service => service.InserirObservacao(It.IsAny<uint>(), It.IsAny<uint>(), It.IsAny<string>()),
            Times.Never);
    }

    [TestMethod]
    public void Finalizar_QuandoConcluido_DeveRedirecionarParaAgendaDoDia()
    {
        agendamentoServiceMock
            .Setup(service => service.ConcluirAgendamento(idAgendamento, idEstabelecimentoEsperado))
            .Returns(true);

        var resultado = controller.Finalizar(idAgendamento);

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirect.ActionName);
        Assert.AreEqual("AgendamentoDeClientes", redirect.ControllerName);
        Assert.AreEqual(new DateTime(2026, 12, 10), redirect.RouteValues!["data"]);
        Assert.AreEqual("dia", redirect.RouteValues["visualizacao"]);
        agendamentoServiceMock.Verify(
            service => service.ConcluirAgendamento(idAgendamento, idEstabelecimentoEsperado),
            Times.Once);
    }

    [TestMethod]
    public void Finalizar_QuandoServiceRetornaFalse_DeveVoltarParaAtenderComMensagem()
    {
        agendamentoServiceMock
            .Setup(service => service.ConcluirAgendamento(idAgendamento, idEstabelecimentoEsperado))
            .Returns(false);

        var resultado = controller.Finalizar(idAgendamento);

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(ExecutarProcedimentoController.Atender), redirect.ActionName);
        Assert.IsNull(redirect.ControllerName);
        Assert.AreEqual(idAgendamento, redirect.RouteValues!["id"]);
        Assert.IsNotNull(controller.TempData["ErrorMessage"]);
    }

    [TestMethod]
    public void Finalizar_QuandoAgendamentoNaoExiste_DeveRetornarNotFound()
    {
        var resultado = controller.Finalizar(idAgendamentoInexistente);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        agendamentoServiceMock.Verify(
            service => service.ConcluirAgendamento(It.IsAny<uint>(), It.IsAny<uint>()),
            Times.Never);
    }

    private static ExecutarProcedimentoDTO CriarExecutarProcedimentoDTO(
    params HistoricoAtendimentoDTO[] historico)
    {
        return new ExecutarProcedimentoDTO
        {
            IdAgendamento = idAgendamento,
            IdProfissional = idProfissional,
            IdsServicos = [1, 2],
            NomeCliente = "Fulaninho da Costa",
            NomesServicos = "Corte, Barba",
            DataHoraAtendimento = new DateTime(2026, 12, 10, 9, 0, 0),
            Observacoes = "Prefere máquina 2",
            Historico = historico
        };
    }

    private static Agendamento CriarAgendamento(string? observacoes = null)
    {
        return new Agendamento
        {
            Id = idAgendamento,
            IdEstabelecimento = idEstabelecimentoEsperado,
            IdProfissional = idProfissional,
            IdPessoaCliente = 3,
            DataHoraAtendimento = new DateTime(2026, 12, 10, 9, 0, 0),
            StatusAgendamento = "SP",
            StatusPagamento = "MA",
            Observacoes = observacoes,
            IdPessoaClienteNavigation = new Pessoa { Id = 3, Nome = "Fulaninho da Costa" },
            Agendamentoservicos = new List<Agendamentoservico>
            {
                new Agendamentoservico
                {
                    IdServico = 1,
                    IdServicoNavigation = new Servico { Id = 1, Nome = "Corte" }
                },
                new Agendamentoservico
                {
                    IdServico = 2,
                    IdServicoNavigation = new Servico { Id = 2, Nome = "Barba" }
                }
            }
        };
    }

    private static Servicoprofissional CriarServicoProfissional(
        uint idServico,
        string nomeServico,
        sbyte exigeAnamnese,
        string formAnamnese)
    {
        return new Servicoprofissional
        {
            IdProfissional = idProfissional,
            IdEstabelecimento = idEstabelecimentoEsperado,
            IdServico = idServico,
            ExigeAnamnese = exigeAnamnese,
            FormAnamnese = formAnamnese,
            QuandoPagarSinal = string.Empty,
            IdServicoNavigation = new Servico { Id = idServico, Nome = nomeServico }
        };
    }
}