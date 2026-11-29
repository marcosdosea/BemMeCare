using BemMeCareWeb.Mappers;
using Core.Service;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers;

public class ResponderAnamneseController : Controller
{
    private const uint IdEstabelecimentoProvisorio = 1;
    private const uint IdPessoaClienteProvisorio = 1;

    private readonly IResponderAnamneseService responderAnamneseService;

    public ResponderAnamneseController(IResponderAnamneseService responderAnamneseService)
    {
        this.responderAnamneseService = responderAnamneseService;
    }

    public IActionResult Index(uint idAgendamento)
    {
        var anamnese = responderAnamneseService.GetByAgendamento(
            idAgendamento,
            IdPessoaClienteProvisorio,
            IdEstabelecimentoProvisorio);
        if (anamnese == null)
        {
            return NotFound();
        }

        return View(anamnese.ToViewModel());
    }
}
