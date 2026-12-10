using BemMeCareWeb.Controllers;
using BemMeCareWeb.Models;
using Core.DTO;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace BemMeCareWebTests.Controllers;

[TestClass]
public class ResponderAnamneseControllerTests
{
    private Mock<IResponderAnamneseService> responderAnamneseServiceMock = null!;
    private ResponderAnamneseController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        responderAnamneseServiceMock = new Mock<IResponderAnamneseService>();
        controller = new ResponderAnamneseController(responderAnamneseServiceMock.Object);
    }

    [TestMethod]
    public void Index_QuandoAgendamentoPossuiVariosFormularios_DeveExibirTodos()
    {
        responderAnamneseServiceMock
            .Setup(service => service.GetByAgendamento(100, 1, 1))
            .Returns([
                new AnamneseServicoDTO
                {
                    IdServico = 10,
                    NomeServico = "Corte",
                    NomeProfissional = "Profissional",
                    UrlFormulario = "https://forms.gle/corte"
                },
                new AnamneseServicoDTO
                {
                    IdServico = 11,
                    NomeServico = "Escova",
                    NomeProfissional = "Profissional",
                    UrlFormulario = "https://forms.gle/escova"
                }
            ]);

        var resultado = controller.Index(100);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var viewModel = Assert.IsInstanceOfType<ResponderAnamneseViewModel>(viewResult.Model);
        Assert.AreEqual("Profissional", viewModel.NomeProfissional);
        Assert.AreEqual(2, viewModel.Formularios.Count);
        Assert.AreEqual(10u, viewModel.Formularios.First().IdServico);
        Assert.AreEqual(11u, viewModel.Formularios.Last().IdServico);
        responderAnamneseServiceMock.Verify(
            service => service.GetByAgendamento(100, 1, 1),
            Times.Once);
    }

    [TestMethod]
    public void Index_QuandoNaoHaFormulariosDisponiveis_DeveRetornarNotFound()
    {
        responderAnamneseServiceMock
            .Setup(service => service.GetByAgendamento(100, 1, 1))
            .Returns([]);

        var resultado = controller.Index(100);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        responderAnamneseServiceMock.Verify(
            service => service.GetByAgendamento(100, 1, 1),
            Times.Once);
    }

    [TestMethod]
    public void Index_QuandoEstabelecimentoEhInformado_DeveBuscarAnamneseNesseEstabelecimento()
    {
        responderAnamneseServiceMock
            .Setup(service => service.GetByAgendamento(100, 1, 2))
            .Returns([
                new AnamneseServicoDTO
                {
                    IdServico = 10,
                    NomeServico = "Corte",
                    NomeProfissional = "Profissional",
                    UrlFormulario = "https://forms.gle/corte"
                }
            ]);

        var resultado = controller.Index(100, 2);

        Assert.IsInstanceOfType<ViewResult>(resultado);
        responderAnamneseServiceMock.Verify(
            service => service.GetByAgendamento(100, 1, 2),
            Times.Once);
    }
}
