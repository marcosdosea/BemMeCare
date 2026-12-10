using BemMeCareWeb.Controllers;
using BemMeCareWeb.Models;
using Core;
using Core.DTO;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace BemMeCareWebTests.Controllers;

[TestClass]
public class EstabelecimentoPreferenciaControllerTests
{
    private const uint idClienteEsperado = 1;

    private Mock<IEstabelecimentoService> estabelecimentoServiceMock = null!;
    private Mock<IAgendamentoService> agendamentoServiceMock = null!;
    private Mock<IPessoaService> pessoaServiceMock = null!;
    private Mock<IResponderAnamneseService> responderAnamneseServiceMock = null!;
    private EstabelecimentoPreferenciaController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        estabelecimentoServiceMock = new Mock<IEstabelecimentoService>();
        agendamentoServiceMock = new Mock<IAgendamentoService>();
        pessoaServiceMock = new Mock<IPessoaService>();
        responderAnamneseServiceMock = new Mock<IResponderAnamneseService>();

        pessoaServiceMock
            .Setup(service => service.Get(10))
            .Returns(new Pessoa { Id = 10, Nome = "Maria Silva" });

        estabelecimentoServiceMock
            .Setup(service => service.GetByPreferencia(idClienteEsperado))
            .Returns(ObterEstabelecimentosDeTeste());

        estabelecimentoServiceMock
            .Setup(service => service.Get(1))
            .Returns(ObterEstabelecimentoAlvo());

        estabelecimentoServiceMock
            .Setup(service => service.Get(999))
            .Returns((Estabelecimento?)null);
        estabelecimentoServiceMock
            .Setup(service => service.Get(2))
            .Returns(new Estabelecimento { Id = 2, Nome = "Outro estabelecimento" });

        agendamentoServiceMock
            .Setup(service => service.GetAllPreferencia(idClienteEsperado, 1))
            .Returns(ObterAgendamentosDeTeste());
        responderAnamneseServiceMock
            .Setup(service => service.GetIdsAgendamentosComAnamnese(
                It.IsAny<IEnumerable<uint>>(),
                It.IsAny<uint>(),
                It.IsAny<uint>()))
            .Returns([]);

        controller = new EstabelecimentoPreferenciaController(
            estabelecimentoServiceMock.Object,
            agendamentoServiceMock.Object,
            pessoaServiceMock.Object,
            responderAnamneseServiceMock.Object);
    }

    [TestMethod]
    public void Index_QuandoChamado_DeveRetornarViewComEstabelecimentosDePreferencia()
    {
        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var estabelecimentos = Assert.IsInstanceOfType<IEnumerable<EstabelecimentoPreferenciaViewModel>>(
            viewResult.ViewData.Model);

        Assert.HasCount(2, estabelecimentos);

        var primeiro = estabelecimentos.First();
        Assert.AreEqual(1u, primeiro.IdEstabelecimento);
        Assert.AreEqual("Salão Bem Me Care", primeiro.NomeEstabelecimento);
        Assert.AreEqual("Maria Silva", primeiro.NomeDono);

        estabelecimentoServiceMock.Verify(
            service => service.GetByPreferencia(idClienteEsperado),
            Times.Once);
    }

    [TestMethod]
    public void Index_QuandoNaoExistemPreferencias_DeveRetornarViewComColecaoVazia()
    {
        // Arrange
        estabelecimentoServiceMock
            .Setup(service => service.GetByPreferencia(idClienteEsperado))
            .Returns(Array.Empty<Estabelecimento>());

        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var estabelecimentos = Assert.IsInstanceOfType<IEnumerable<EstabelecimentoPreferenciaViewModel>>(
            viewResult.ViewData.Model);

        Assert.IsEmpty(estabelecimentos);

        estabelecimentoServiceMock.Verify(
            service => service.GetByPreferencia(idClienteEsperado),
            Times.Once);
    }

    [TestMethod]
    public void Details_QuandoEstabelecimentoExiste_DeveRetornarViewComAgendamentos()
    {
        // Act
        var resultado = controller.Details(1);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var model = Assert.IsInstanceOfType<EstabelecimentoPreferenciaDetailsViewModel>(
            viewResult.ViewData.Model);

        Assert.AreEqual(1u, model.IdEstabelecimento);
        Assert.AreEqual("Salão Bem Me Care", model.NomeEstabelecimento);
        Assert.HasCount(1, model.Agendamentos);
        Assert.AreEqual("Agendado", model.Agendamentos.First().Status);
        Assert.IsEmpty(model.IdsAgendamentosComAnamnese);

        estabelecimentoServiceMock.Verify(service => service.Get(1), Times.Once);
        agendamentoServiceMock.Verify(
            service => service.GetAllPreferencia(idClienteEsperado, 1),
            Times.Once);
    }

    [TestMethod]
    public void Details_QuandoEstabelecimentoNaoExiste_DeveRetornarNotFound()
    {
        // Act
        var resultado = controller.Details(999);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);

        estabelecimentoServiceMock.Verify(service => service.Get(999), Times.Once);
        agendamentoServiceMock.Verify(
            service => service.GetAllPreferencia(It.IsAny<uint>(), It.IsAny<uint>()),
            Times.Never);
    }

    [TestMethod]
    public void Details_QuandoAgendamentoPossuiAnamnese_DeveLiberarAcessoAoFormulario()
    {
        responderAnamneseServiceMock
            .Setup(service => service.GetIdsAgendamentosComAnamnese(
                It.Is<IEnumerable<uint>>(ids => ids.Contains(25u)),
                idClienteEsperado,
                1))
            .Returns([25]);

        var resultado = controller.Details(1);

        var model = Assert.IsInstanceOfType<EstabelecimentoPreferenciaDetailsViewModel>(
            Assert.IsInstanceOfType<ViewResult>(resultado).Model);
        Assert.IsTrue(model.IdsAgendamentosComAnamnese.Contains(25));
        responderAnamneseServiceMock.Verify(
            service => service.GetIdsAgendamentosComAnamnese(
                It.Is<IEnumerable<uint>>(ids => ids.Contains(25u)),
                idClienteEsperado,
                1),
            Times.Once);
    }

    [TestMethod]
    public void Details_QuandoAgendamentoEstaCancelado_NaoDeveBuscarAnamnese()
    {
        agendamentoServiceMock
            .Setup(service => service.GetAllPreferencia(idClienteEsperado, 1))
            .Returns([
                new AgendamentoPreferenciaDTO
                {
                    IdAgendamento = 25,
                    Status = "CA"
                }
            ]);

        var resultado = controller.Details(1);

        var model = Assert.IsInstanceOfType<EstabelecimentoPreferenciaDetailsViewModel>(
            Assert.IsInstanceOfType<ViewResult>(resultado).Model);
        Assert.IsEmpty(model.IdsAgendamentosComAnamnese);
        responderAnamneseServiceMock.Verify(
            service => service.GetIdsAgendamentosComAnamnese(
                It.IsAny<IEnumerable<uint>>(),
                It.IsAny<uint>(),
                It.IsAny<uint>()),
            Times.Never);
    }

    [TestMethod]
    public void Details_QuandoEstabelecimentoNaoEhUm_DeveValidarAnamneseNoEstabelecimentoSelecionado()
    {
        agendamentoServiceMock
            .Setup(service => service.GetAllPreferencia(idClienteEsperado, 2))
            .Returns([
                new AgendamentoPreferenciaDTO
                {
                    IdAgendamento = 25,
                    Status = "PE"
                }
            ]);
        responderAnamneseServiceMock
            .Setup(service => service.GetIdsAgendamentosComAnamnese(
                It.Is<IEnumerable<uint>>(ids => ids.Contains(25u)),
                idClienteEsperado,
                2))
            .Returns([25]);

        var resultado = controller.Details(2);

        var model = Assert.IsInstanceOfType<EstabelecimentoPreferenciaDetailsViewModel>(
            Assert.IsInstanceOfType<ViewResult>(resultado).Model);
        Assert.AreEqual(2u, model.IdEstabelecimento);
        Assert.IsTrue(model.IdsAgendamentosComAnamnese.Contains(25));
        responderAnamneseServiceMock.Verify(
            service => service.GetIdsAgendamentosComAnamnese(
                It.Is<IEnumerable<uint>>(ids => ids.Contains(25u)),
                idClienteEsperado,
                2),
            Times.Once);
    }

    [TestMethod]
    public void CreateGet_QuandoEstabelecimentoExiste_DeveRetornarViewComDadosDoEstabelecimento()
    {
        // Act
        var resultado = controller.Create(1);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var model = Assert.IsInstanceOfType<EstabelecimentoPreferenciaViewModel>(
            viewResult.ViewData.Model);

        Assert.AreEqual(1u, model.IdEstabelecimento);
        Assert.AreEqual("Salão Bem Me Care", model.NomeEstabelecimento);
        Assert.AreEqual("Maria Silva", model.NomeDono);
        Assert.AreEqual("Rua das Flores", model.Rua);
        Assert.AreEqual("Aracaju", model.Cidade);
        Assert.AreEqual("SE", model.Estado);

        estabelecimentoServiceMock.Verify(service => service.Get(1), Times.Once);
    }

    [TestMethod]
    public void CreateGet_QuandoEstabelecimentoNaoExiste_DeveRetornarViewComModeloVazio()
    {
        // Act
        var resultado = controller.Create(999);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var model = Assert.IsInstanceOfType<EstabelecimentoPreferenciaViewModel>(
            viewResult.ViewData.Model);

        Assert.AreEqual(0u, model.IdEstabelecimento);
        Assert.IsTrue(string.IsNullOrEmpty(model.NomeEstabelecimento));

        estabelecimentoServiceMock.Verify(service => service.Get(999), Times.Once);
    }

    [TestMethod]
    public void CreatePost_QuandoModeloValidoEEstabelecimentoExiste_DeveCriarPreferenciaERedirecionarParaIndex()
    {
        // Arrange
        var viewModel = new EstabelecimentoPreferenciaViewModel { IdEstabelecimento = 1 };

        // Act
        var resultado = controller.Create(viewModel);

        // Assert
        var redirectResult = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(EstabelecimentoPreferenciaController.Index), redirectResult.ActionName);

        estabelecimentoServiceMock.Verify(service => service.Get(1), Times.Once);
        estabelecimentoServiceMock.Verify(
            service => service.CreatePreferencia(idClienteEsperado, 1),
            Times.Once);
    }

    [TestMethod]
    public void CreatePost_QuandoModelStateInvalido_DeveRetornarViewSemCriarPreferencia()
    {
        // Arrange
        var viewModel = new EstabelecimentoPreferenciaViewModel { IdEstabelecimento = 0 };
        controller.ModelState.AddModelError("IdEstabelecimento", "Código inválido");

        // Act
        var resultado = controller.Create(viewModel);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.AreSame(viewModel, viewResult.ViewData.Model);

        estabelecimentoServiceMock.Verify(service => service.Get(It.IsAny<uint>()), Times.Never);
        estabelecimentoServiceMock.Verify(
            service => service.CreatePreferencia(It.IsAny<uint>(), It.IsAny<uint>()),
            Times.Never);
    }

    [TestMethod]
    public void CreatePost_QuandoEstabelecimentoNaoExiste_DeveRetornarViewComErroNoModelState()
    {
        // Arrange
        var viewModel = new EstabelecimentoPreferenciaViewModel { IdEstabelecimento = 999 };

        // Act
        var resultado = controller.Create(viewModel);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.AreSame(viewModel, viewResult.ViewData.Model);
        Assert.IsFalse(controller.ModelState.IsValid);

        estabelecimentoServiceMock.Verify(service => service.Get(999), Times.Once);
        estabelecimentoServiceMock.Verify(
            service => service.CreatePreferencia(It.IsAny<uint>(), It.IsAny<uint>()),
            Times.Never);
    }

    [TestMethod]
    public void DeletePost_QuandoClienteNaoPossuiPreferencia_DeveRedirecionarParaIndexSemExcluir()
    {
        // Act
        var resultado = controller.Delete(999);

        // Assert
        var redirectResult = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(EstabelecimentoPreferenciaController.Index), redirectResult.ActionName);

        estabelecimentoServiceMock.Verify(
            service => service.GetByPreferencia(idClienteEsperado),
            Times.Once);
        estabelecimentoServiceMock.Verify(
            service => service.DeletePreferencia(It.IsAny<uint>(), It.IsAny<uint>()),
            Times.Never);
    }

    [TestMethod]
    public void DeletePost_QuandoClientePossuiPreferencia_DeveExcluirERedirecionarParaIndex()
    {
        // Act
        var resultado = controller.Delete(1);

        // Assert
        var redirectResult = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(EstabelecimentoPreferenciaController.Index), redirectResult.ActionName);

        estabelecimentoServiceMock.Verify(
            service => service.GetByPreferencia(idClienteEsperado),
            Times.Once);
        estabelecimentoServiceMock.Verify(
            service => service.DeletePreferencia(idClienteEsperado, 1),
            Times.Once);
    }

    private static Estabelecimento ObterEstabelecimentoAlvo()
    {
        return new Estabelecimento
        {
            Id = 1,
            Nome = "Salão Bem Me Care",
            Rua = "Rua das Flores",
            Cidade = "Aracaju",
            Estado = "SE",
            IdPessoa = 10,
            IdPessoaNavigation = new Pessoa { Id = 10, Nome = "Maria Silva" }
        };
    }

    private static IEnumerable<Estabelecimento> ObterEstabelecimentosDeTeste()
    {
        return
        [
            ObterEstabelecimentoAlvo(),
            new Estabelecimento
            {
                Id = 2,
                Nome = "Barbearia Central",
                Rua = "Av. Brasil",
                Cidade = "Aracaju",
                Estado = "SE",
                IdPessoa = 11,
                IdPessoaNavigation = new Pessoa { Id = 11, Nome = "João Santos" }
            }
        ];
    }

    private static IEnumerable<AgendamentoPreferenciaDTO> ObterAgendamentosDeTeste()
    {
        return
        [
            new AgendamentoPreferenciaDTO
            {
                IdAgendamento = 25,
                NomeProfissional = "Ana Paula",
                Servicos = ["Corte", "Escova"],
                PrecoTotal = 120.00m,
                DuracaoTotalEmMinutos = 60,
                HorarioAtendimento = new DateTime(2026, 12, 10, 14, 0, 0),
                Status = "Agendado"
            }
        ];
    }
}
