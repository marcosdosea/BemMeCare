using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers
{
    [AllowAnonymous]
    public class EstabelecimentoPreferenciaController : Controller
    {
        // ID provisório que depois será obtido automaticamente pelo usuário logado no sistema
        private const uint idClienteProvisorio = 1;
        private readonly IEstabelecimentoService estabelecimentoService;
        private readonly IAgendamentoService agendamentoService;
        private readonly IPessoaService pessoaService;
        private readonly IResponderAnamneseService responderAnamneseService;

        public EstabelecimentoPreferenciaController(
            IEstabelecimentoService estabelecimentoService,
            IAgendamentoService agendamentoService,
            IPessoaService pessoaService,
            IResponderAnamneseService responderAnamneseService)
        {
            this.estabelecimentoService = estabelecimentoService;
            this.agendamentoService = agendamentoService;
            this.pessoaService = pessoaService;
            this.responderAnamneseService = responderAnamneseService;
        }

        // GET: EstabelecimentoPreferenciaController
        public ActionResult Index()
        {
            var idCliente = idClienteProvisorio;
            // Quando a sessão estiver configurada: HttpContext.Session.GetString("NomeUsuario") ?? "Cliente"
            ViewBag.NomeCliente = "Ana Carla";
            var listaEstabelecimentos = estabelecimentoService.GetByPreferencia(idCliente);
            var listaEstabelecimentoViewModel = listaEstabelecimentos.ToPreferenciaViewModel();
            return View(listaEstabelecimentoViewModel);
        }

        // GET: EstabelecimentoPreferenciaController/Details/5
        public ActionResult Details(uint id)
        {
            var estabelecimento = estabelecimentoService.Get(id);
            if (estabelecimento == null)
            {
                return NotFound();
            }

            var agendamentos = agendamentoService.GetAllPreferencia(idClienteProvisorio, id).ToList();
            var idsAgendamentosElegiveis = agendamentos
                .Where(agendamento => agendamento.Status != "CA")
                .Select(agendamento => agendamento.IdAgendamento)
                .ToArray();
            var idsAgendamentosComAnamnese = idsAgendamentosElegiveis.Length == 0
                ? []
                : responderAnamneseService.GetIdsAgendamentosComAnamnese(
                    idsAgendamentosElegiveis,
                    idClienteProvisorio,
                    id).ToHashSet();
            var viewModel = new EstabelecimentoPreferenciaDetailsViewModel
            {
                IdEstabelecimento = estabelecimento.Id,
                NomeEstabelecimento = estabelecimento.Nome,
                Agendamentos = agendamentos,
                IdsAgendamentosComAnamnese = idsAgendamentosComAnamnese
            };

            return View(viewModel);
        }

        // GET: EstabelecimentoPreferenciaController/Create/5
        public ActionResult Create(uint id)
        {
            var estabelecimento = estabelecimentoService.Get(id);
            if (estabelecimento == null)
            {
                ModelState.AddModelError(string.Empty, "Estabelecimento não encontrado.");
                return View(new EstabelecimentoPreferenciaViewModel());
            }

            var viewModel = estabelecimento.ToPreferenciaViewModel();
            viewModel.NomeDono = pessoaService.Get(estabelecimento.IdPessoa)?.Nome;
            return View(viewModel);
        }

        // POST: EstabelecimentoPreferenciaController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(EstabelecimentoPreferenciaViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(viewModel);
            }

            var estabelecimento = estabelecimentoService.Get(viewModel.IdEstabelecimento);
            if (estabelecimento == null)
            {
                ModelState.AddModelError(string.Empty, "Algo deu errado! Não foi possível realizar a operação.");
                return View(viewModel);
            }

            estabelecimentoService.CreatePreferencia(idClienteProvisorio, viewModel.IdEstabelecimento);
            return RedirectToAction(nameof(Index));
        }

        // POST: EstabelecimentoPreferenciaController/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(uint idEstabelecimento)
        {
            var possuiPreferencia = estabelecimentoService
                .GetByPreferencia(idClienteProvisorio)
                .Any(e => e.Id == idEstabelecimento);

            if (!possuiPreferencia)
            {
                return RedirectToAction(nameof(Index));
            }

            estabelecimentoService.DeletePreferencia(idClienteProvisorio, idEstabelecimento);
            return RedirectToAction(nameof(Index));
        }
    }
}
