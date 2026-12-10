using BemMeCareWeb.Mappers;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers;

[AllowAnonymous]
public class ResponderAnamneseController : Controller
{
    private const uint IdEstabelecimentoProvisorio = 1;
    private const uint IdPessoaClienteProvisorio = 1;

    private readonly IResponderAnamneseService responderAnamneseService;

    public ResponderAnamneseController(IResponderAnamneseService responderAnamneseService)
    {
        this.responderAnamneseService = responderAnamneseService;
    }

    public IActionResult Index(
        uint idAgendamento,
        uint idEstabelecimento = IdEstabelecimentoProvisorio)
    {
        var anamneses = responderAnamneseService.GetByAgendamento(
            idAgendamento,
            IdPessoaClienteProvisorio,
            idEstabelecimento)
            .ToList();

        if (anamneses.Count == 0)
        {
            return NotFound();
        }

        return View(anamneses.ToViewModel());
    }
}
