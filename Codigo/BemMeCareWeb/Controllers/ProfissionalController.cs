using Microsoft.AspNetCore.Authorization;
using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core;
using Core.Identity.Data;
using Core.Service;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BemMeCareWeb.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class ProfissionalController : Controller
    {
        // ID provisório que depois será obtido automaticamente pelo usuário logado no sistema
        private const uint idEstabelecimentoProvisorio = 1;

        private readonly IProfissionalService profissionalService;
        private readonly ICategoriaService categoriaService;
        private readonly IServicoService servicoService;
        private readonly IPessoaService pessoaService;
        private readonly UserManager<UsuarioIdentity> userManager;
        private readonly SignInManager<UsuarioIdentity> signInManager;

        public ProfissionalController(
            IProfissionalService profissionalService,
            ICategoriaService categoriaService,
            IServicoService servicoService,
            IPessoaService pessoaService,
            UserManager<UsuarioIdentity> userManager,
            SignInManager<UsuarioIdentity> signInManager)
        {
            this.profissionalService = profissionalService;
            this.categoriaService = categoriaService;
            this.servicoService = servicoService;
            this.pessoaService = pessoaService;
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        // GET: ProfissionalController
        public ActionResult Index()
        {
            var listaProfissionais = profissionalService.GetAll();
            var listaProfissionaisViewModel = listaProfissionais.ToViewModel().ToList();

            var pessoas = pessoaService.GetAll().ToDictionary(p => p.Id, p => p.Nome);
            foreach (var item in listaProfissionaisViewModel)
            {
                if (string.IsNullOrEmpty(item.Nome) && pessoas.TryGetValue(item.IdPessoa, out var nomePessoa))
                {
                    item.Nome = nomePessoa;
                }
            }

            return View(listaProfissionaisViewModel);
        }

        // GET: ProfissionalController/Details/5
        public ActionResult Details(uint id)
        {
            var profissional = profissionalService.Get(id);
            var profissionalViewModel = profissional?.ToViewModel() ?? new ProfissionalViewModel();

            if (profissional != null && string.IsNullOrEmpty(profissionalViewModel.Nome))
            {
                var pessoa = pessoaService.Get(id);
                if (pessoa != null)
                {
                    profissionalViewModel.Nome = pessoa.Nome;
                    profissionalViewModel.Cpf = pessoa.Cpf;
                }
            }

            return View(profissionalViewModel);
        }

        // GET: ProfissionalController/Create
        public ActionResult Create()
        {
            var profissionalViewModel = new ProfissionalViewModel
            {
                GerirHorario = 0,
                EstaAtivo = 1,
                GerirServico = 0,
                ReceberPagamentoDireto = 0,
                DuracaoIntervaloTempo = 0,
                EProfissional = 1,
                EAtendente = 0
            };
            CarregarListas(profissionalViewModel);
            return View(profissionalViewModel);
        }

        // POST: ProfissionalController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ProfissionalViewModel profissionalViewModel)
        {
            if (ModelState.IsValid)
            {
                profissionalViewModel.IdEstabelecimento = idEstabelecimentoProvisorio;

                if (profissionalViewModel.IdPessoa == 0 && !string.IsNullOrWhiteSpace(profissionalViewModel.Cpf))
                {
                    var pessoa = BuscarPessoaPorCpf(profissionalViewModel.Cpf);
                    if (pessoa == null)
                    {
                        ModelState.AddModelError(nameof(ProfissionalViewModel.Cpf), "CPF não encontrado no sistema. Cadastre a Pessoa primeiro.");
                        CarregarListas(profissionalViewModel);
                        return View(profissionalViewModel);
                    }
                    profissionalViewModel.IdPessoa = pessoa.Id;
                }

                var profissional = profissionalViewModel.ToEntity();
                profissionalService.Create(profissional);
                AtualizarRoleDaPessoa(profissional);
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: ProfissionalController/Edit/5
        public ActionResult Edit(uint id)
        {
            var profissional = profissionalService.Get(id);
            var profissionalViewModel = profissional?.ToViewModel() ?? new ProfissionalViewModel();

            if (profissional != null && string.IsNullOrEmpty(profissionalViewModel.Cpf))
            {
                var pessoa = pessoaService.Get(id);
                if (pessoa != null)
                {
                    profissionalViewModel.Nome = pessoa.Nome;
                    profissionalViewModel.Cpf = pessoa.Cpf;
                }
            }

            CarregarListas(profissionalViewModel);
            return View(profissionalViewModel);
        }

        // POST: ProfissionalController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ProfissionalViewModel profissionalViewModel)
        {
            if (ModelState.IsValid)
            {
                profissionalViewModel.IdEstabelecimento = idEstabelecimentoProvisorio;
                var profissional = profissionalViewModel.ToEntity();
                profissionalService.Edit(profissional);
                AtualizarRoleDaPessoa(profissional);
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: ProfissionalController/Delete/5
        public ActionResult Delete(uint id)
        {
            var profissional = profissionalService.Get(id);
            var profissionalViewModel = profissional?.ToViewModel() ?? new ProfissionalViewModel();

            if (profissional != null && string.IsNullOrEmpty(profissionalViewModel.Nome))
            {
                profissionalViewModel.Nome = pessoaService.Get(id)?.Nome;
            }

            // O CPF começa vazio para o usuário digitar e confirmar a remoção
            profissionalViewModel.Cpf = string.Empty;

            return View(profissionalViewModel);
        }

        // POST: ProfissionalController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(ProfissionalViewModel profissionalViewModel)
        {
            var pessoa = pessoaService.Get(profissionalViewModel.IdPessoa);
            if (pessoa != null)
            {
                var cpfDigitado = new string((profissionalViewModel.Cpf ?? string.Empty).Where(char.IsDigit).ToArray());
                var cpfPessoa = new string((pessoa.Cpf ?? string.Empty).Where(char.IsDigit).ToArray());

                if (string.IsNullOrEmpty(cpfDigitado) || cpfDigitado != cpfPessoa)
                {
                    ModelState.AddModelError(nameof(ProfissionalViewModel.Cpf), "O CPF informado não confere com o profissional selecionado.");
                    profissionalViewModel.Nome = pessoa.Nome;
                    return View(profissionalViewModel);
                }
            }

            profissionalService.Delete(profissionalViewModel.IdPessoa);
            return RedirectToAction(nameof(Index));
        }

        private void CarregarListas(ProfissionalViewModel profissionalViewModel)
        {
            var categorias = categoriaService.GetAll(idEstabelecimentoProvisorio);
            var servicos = servicoService.GetAll(idEstabelecimentoProvisorio)
                .Where(servico => servico.IdEstabelecimento == idEstabelecimentoProvisorio);

            profissionalViewModel.ListaCategorias = new MultiSelectList(
                categorias, nameof(Categorium.Id), nameof(Categorium.Nome), profissionalViewModel.IdCategoriasSelecionadas);
            profissionalViewModel.ServicosDisponiveis = servicos;
        }

        private Pessoa? BuscarPessoaPorCpf(string cpf)
        {
            var cpfSomenteNumeros = new string(cpf.Where(char.IsDigit).ToArray());
            return pessoaService.GetAll()
                .FirstOrDefault(pessoa => new string(pessoa.Cpf.Where(char.IsDigit).ToArray()) == cpfSomenteNumeros);
        }

        private void AtualizarRoleDaPessoa(Profissional profissional)
        {
            var roleAtual = profissional.EProfissional == 1
                ? "Profissional"
                : profissional.EAtendente == 1
                    ? "Atendente"
                    : null;

            if (roleAtual == null)
            {
                return;
            }

            var pessoa = pessoaService.Get(profissional.IdPessoa);
            if (string.IsNullOrWhiteSpace(pessoa?.IdIdentity))
            {
                throw new InvalidOperationException(
                    $"A Pessoa {profissional.IdPessoa} não possui uma conta Identity vinculada.");
            }

            var usuario = userManager.FindByIdAsync(pessoa.IdIdentity).GetAwaiter().GetResult();
            if (usuario == null)
            {
                throw new InvalidOperationException(
                    $"Não foi encontrada a conta Identity vinculada à Pessoa {profissional.IdPessoa}.");
            }

            var roleAnterior = roleAtual == "Profissional" ? "Atendente" : "Profissional";
            var alterouRoles = false;

            if (userManager.IsInRoleAsync(usuario, roleAnterior).GetAwaiter().GetResult())
            {
                var resultadoRemocao = userManager.RemoveFromRoleAsync(usuario, roleAnterior).GetAwaiter().GetResult();
                if (!resultadoRemocao.Succeeded)
                {
                    var erros = string.Join("; ", resultadoRemocao.Errors.Select(erro => erro.Description));
                    throw new InvalidOperationException(
                        $"Não foi possível remover a role {roleAnterior}: {erros}");
                }

                alterouRoles = true;
            }

            if (!userManager.IsInRoleAsync(usuario, roleAtual).GetAwaiter().GetResult())
            {
                var resultadoAdicao = userManager.AddToRoleAsync(usuario, roleAtual).GetAwaiter().GetResult();
                if (!resultadoAdicao.Succeeded)
                {
                    var erros = string.Join("; ", resultadoAdicao.Errors.Select(erro => erro.Description));
                    throw new InvalidOperationException(
                        $"Não foi possível adicionar a role {roleAtual}: {erros}");
                }

                alterouRoles = true;
            }

            if (alterouRoles && userManager.GetUserId(User) == usuario.Id)
            {
                signInManager.RefreshSignInAsync(usuario).GetAwaiter().GetResult();
            }
        }
    }
}