using Microsoft.AspNetCore.Authorization;
using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core.Service;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers
{
    [Authorize(Roles = "Administrador,Profissional")]
    public class HorarioController : Controller
    {
        // ID provisÃ³rio que depois serÃ¡ obtido automaticamente pelo usuÃ¡rio logado no sistema
        private const uint IdEstabelecimentoProvisorio = 1;
        private readonly IHorarioService horarioService;
        private readonly IPessoaService? pessoaService;
        private readonly IEstabelecimentoService? estabelecimentoService;

        public HorarioController(
            IHorarioService horarioService,
            IPessoaService? pessoaService = null,
            IEstabelecimentoService? estabelecimentoService = null)
        {
            this.horarioService = horarioService;
            this.pessoaService = pessoaService;
            this.estabelecimentoService = estabelecimentoService;
        }

        // GET: HorarioController
        public ActionResult Index(uint? idProfissional = null, string? diaSemana = null)
        {
            var idEstabelecimento = IdEstabelecimentoProvisorio;
            IEnumerable<Core.Horario> horarios;

            if (idProfissional.HasValue && !string.IsNullOrWhiteSpace(diaSemana))
            {
                horarios = horarioService.GetByDiaSemana(diaSemana, idProfissional.Value, idEstabelecimento);
            }
            else if (idProfissional.HasValue)
            {
                horarios = horarioService.GetByProfissional(idProfissional.Value, idEstabelecimento);
            }
            else
            {
                horarios = horarioService.GetAll(idEstabelecimento);
            }

            var listaHorarioViewModel = horarios.ToViewModel();
            return View(listaHorarioViewModel);
        }

        // GET: HorarioController/Details/5
        public ActionResult Details(uint id)
        {
            var idEstabelecimento = IdEstabelecimentoProvisorio;
            var horario = horarioService.Get(id, idEstabelecimento);
            var horarioViewModel = horario != null ? horario.ToViewModel() : new HorarioViewModel();
            PreencherNomesAuxiliares(horarioViewModel);
            return View(horarioViewModel);
        }

        // GET: HorarioController/Create
        public ActionResult Create(uint? idProfissional = null, string? diaSemana = null)
        {
            var horarioViewModel = new HorarioViewModel
            {
                IdProfissional = idProfissional ?? 0,
                DiaSemana = diaSemana ?? string.Empty,
                InicioVigencia = DateTime.Today
            };
            return View(horarioViewModel);
        }

        // POST: HorarioController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(HorarioViewModel horarioViewModel)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    horarioViewModel.IdEstabelecimento = IdEstabelecimentoProvisorio;
                    var horario = horarioViewModel.ToEntity();
                    horarioService.Create(horario);
                    return RedirectToAction(nameof(Index), new { idProfissional = horarioViewModel.IdProfissional, diaSemana = horarioViewModel.DiaSemana });
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            return View(horarioViewModel);
        }

        // GET: HorarioController/Edit/5
        public ActionResult Edit(uint id)
        {
            var idEstabelecimento = IdEstabelecimentoProvisorio;
            var horario = horarioService.Get(id, idEstabelecimento);
            var horarioViewModel = horario != null ? horario.ToViewModel() : new HorarioViewModel();
            return View(horarioViewModel);
        }

        // POST: HorarioController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(HorarioViewModel horarioViewModel)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    horarioViewModel.IdEstabelecimento = IdEstabelecimentoProvisorio;
                    var horario = horarioViewModel.ToEntity();
                    horarioService.Edit(horario);
                    return RedirectToAction(nameof(Index), new { idProfissional = horarioViewModel.IdProfissional, diaSemana = horarioViewModel.DiaSemana });
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            return View(horarioViewModel);
        }

        // GET: HorarioController/Delete/5
        public ActionResult Delete(uint id)
        {
            var idEstabelecimento = IdEstabelecimentoProvisorio;
            var horario = horarioService.Get(id, idEstabelecimento);
            var horarioViewModel = horario != null ? horario.ToViewModel() : new HorarioViewModel();
            PreencherNomesAuxiliares(horarioViewModel);
            return View(horarioViewModel);
        }

        // POST: HorarioController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(HorarioViewModel horarioViewModel)
        {
            horarioViewModel.IdEstabelecimento = IdEstabelecimentoProvisorio;
            horarioService.Delete(horarioViewModel.Id, horarioViewModel.IdEstabelecimento);
            return RedirectToAction(nameof(Index), new { idProfissional = horarioViewModel.IdProfissional, diaSemana = horarioViewModel.DiaSemana });
        }

        private void PreencherNomesAuxiliares(HorarioViewModel viewModel)
        {
            if (pessoaService != null && viewModel.IdProfissional > 0)
            {
                var pessoa = pessoaService.Get(viewModel.IdProfissional);
                if (pessoa != null)
                {
                    viewModel.NomeProfissional = pessoa.Nome;
                }
            }

            if (estabelecimentoService != null && viewModel.IdEstabelecimento > 0)
            {
                var estabelecimento = estabelecimentoService.Get(viewModel.IdEstabelecimento);
                if (estabelecimento != null)
                {
                    viewModel.NomeEstabelecimento = estabelecimento.Nome;
                }
            }
        }
    }
}
