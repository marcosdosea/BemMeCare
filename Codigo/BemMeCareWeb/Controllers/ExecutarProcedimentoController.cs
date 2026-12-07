using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers
{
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
            var agendamento = agendamentoService.Get(id, idEstabelecimentoProvisorio);
            if (agendamento == null)
            {
                return NotFound();
            }

            return View(MontarViewModel(agendamento));
        }

        // POST: ExecutarProcedimentoController/Registrar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Registrar(ExecutarProcedimentoViewModel executarProcedimentoViewModel)
        {
            var agendamento = agendamentoService.Get(
                executarProcedimentoViewModel.IdAgendamento,
                idEstabelecimentoProvisorio);
            if (agendamento == null)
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

            var viewModel = MontarViewModel(agendamento);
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

        private ExecutarProcedimentoViewModel MontarViewModel(Agendamento agendamento)
        {
            var viewModel = agendamento.ToExecutarProcedimentoViewModel();

            viewModel.Historico = agendamentoService
                .GetHistoricoCliente(agendamento.Id, idEstabelecimentoProvisorio)
                .ToHistoricoViewModel()
                .ToList();

            var idsServicosDoAgendamento = agendamento.Agendamentoservicos
                .Select(agendamentoServico => agendamentoServico.IdServico)
                .ToHashSet();
            viewModel.Anamneses = profissionalService
                .GetServicoProfissional(agendamento.IdProfissional, idEstabelecimentoProvisorio)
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