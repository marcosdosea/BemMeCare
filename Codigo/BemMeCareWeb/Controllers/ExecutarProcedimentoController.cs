using Microsoft.AspNetCore.Authorization;
using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Core.DTO;

namespace BemMeCareWeb.Controllers
{
    [Authorize(Roles = "Administrador,Profissional")]
    public class ExecutarProcedimentoController : Controller
    {
        // ID provisório que depois será obtido automaticamente pelo usuário logado no sistema
        private const uint idEstabelecimentoProvisorio = 1;
        private readonly IAgendamentoDeClientesService agendamentoService;
        private readonly IProfissionalService profissionalService;

        public ExecutarProcedimentoController(
            IAgendamentoDeClientesService agendamentoService,
            IProfissionalService profissionalService)
        {
            this.agendamentoService = agendamentoService;
            this.profissionalService = profissionalService;
        }

        // GET: ExecutarProcedimentoController/Atender/5
        public ActionResult Atender(uint id)
        {
            var executarProcedimento = agendamentoService.GetHistoricoCliente(id, idEstabelecimentoProvisorio);
            if (executarProcedimento == null)
            {
                return NotFound();
            }

            return View(MontarViewModel(executarProcedimento));
        }

        // POST: ExecutarProcedimentoController/Registrar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Registrar(ExecutarProcedimentoViewModel executarProcedimentoViewModel)
        {
            var executarProcedimento = agendamentoService.GetHistoricoCliente(
                executarProcedimentoViewModel.IdAgendamento,
                idEstabelecimentoProvisorio);
            if (executarProcedimento == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                if (agendamentoService.InserirObservacao(
                        executarProcedimentoViewModel.IdAgendamento,
                        idEstabelecimentoProvisorio,
                        executarProcedimentoViewModel.Anotacao!))
                {
                    TempData["SuccessMessage"] = "Anotação registrada com sucesso.";
                    return RedirectToAction(nameof(Atender), new { id = executarProcedimentoViewModel.IdAgendamento });
                }

                ModelState.AddModelError(
                    string.Empty,
                    "Não foi possível registrar a anotação. O atendimento pode estar cancelado ou já finalizado.");
            }

            var viewModel = MontarViewModel(executarProcedimento);
            viewModel.Anotacao = executarProcedimentoViewModel.Anotacao;
            return View(nameof(Atender), viewModel);
        }

        // POST: ExecutarProcedimentoController/Finalizar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Finalizar(uint id)
        {
            var agendamento = agendamentoService.Get(id, idEstabelecimentoProvisorio);
            if (agendamento == null)
            {
                return NotFound();
            }

            if (!agendamentoService.ConcluirAgendamento(id, idEstabelecimentoProvisorio))
            {
                TempData["ErrorMessage"] =
                    "Não foi possível finalizar o atendimento. O agendamento pode estar cancelado ou já finalizado.";
                return RedirectToAction(nameof(Atender), new { id });
            }

            return RedirectToAction(
                nameof(AgendamentoDeClientesController.Index),
                "AgendamentoDeClientes",
                new { data = agendamento.DataHoraAtendimento.Date, visualizacao = "dia" });
        }

        private ExecutarProcedimentoViewModel MontarViewModel(ExecutarProcedimentoDTO executarProcedimento)
        {
            var viewModel = executarProcedimento.ToExecutarProcedimentoViewModel();

            var idsServicosDoAgendamento = executarProcedimento.IdsServicos.ToHashSet();
            viewModel.Anamneses = profissionalService
                .GetServicoProfissional(executarProcedimento.IdProfissional, idEstabelecimentoProvisorio)
                .Where(servicoProfissional =>
                    idsServicosDoAgendamento.Contains(servicoProfissional.IdServico) &&
                    servicoProfissional.ExigeAnamnese == 1 &&
                    !string.IsNullOrWhiteSpace(servicoProfissional.FormAnamnese))
                .ToAnamneseLinkViewModel()
                .ToList();

            return viewModel;
        }
    }
}