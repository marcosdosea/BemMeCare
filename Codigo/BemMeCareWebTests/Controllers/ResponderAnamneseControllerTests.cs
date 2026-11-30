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
    public void Index_QuandoFormularioEstaDisponivel_DeveExibirDadosDoServico()
    {
        responderAnamneseServiceMock
            .Setup(service => service.GetByAgendamento(100, 1, 1))
            .Returns(new AnamneseServicoDTO
            {
                IdServico = 10,
                NomeServico = "Corte",
                NomeProfissional = "Profissional",
                UrlFormulario = "https://forms.gle/corte"
            });

        var resultado = controller.Index(100);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var viewModel = Assert.IsInstanceOfType<ResponderAnamneseViewModel>(viewResult.Model);
        Assert.AreEqual(10u, viewModel.IdServico);
        Assert.AreEqual("Corte", viewModel.NomeServico);
        Assert.AreEqual("Profissional", viewModel.NomeProfissional);
        Assert.AreEqual("https://forms.gle/corte", viewModel.UrlFormulario);
        responderAnamneseServiceMock.Verify(
            service => service.GetByAgendamento(100, 1, 1),
            Times.Once);
    }

    [TestMethod]
    public void Index_QuandoFormularioNaoEstaDisponivel_DeveRetornarNotFound()
    {
        responderAnamneseServiceMock
            .Setup(service => service.GetByAgendamento(100, 1, 1))
            .Returns((AnamneseServicoDTO?)null);

        var resultado = controller.Index(100);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        responderAnamneseServiceMock.Verify(
            service => service.GetByAgendamento(100, 1, 1),
            Times.Once);
    }
}
