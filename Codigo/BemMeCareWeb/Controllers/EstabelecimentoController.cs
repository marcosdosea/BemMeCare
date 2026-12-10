using Microsoft.AspNetCore.Authorization;
using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core.Service;
using Core.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class EstabelecimentoController : Controller
    {
        private readonly IEstabelecimentoService estabelecimentoService;
        private readonly IPessoaService pessoaService;
        private readonly UserManager<UsuarioIdentity> userManager;
        private readonly SignInManager<UsuarioIdentity> signInManager;

        public EstabelecimentoController(
            IEstabelecimentoService estabelecimentoService,
            IPessoaService pessoaService,
            UserManager<UsuarioIdentity> userManager,
            SignInManager<UsuarioIdentity> signInManager)
        {
            this.estabelecimentoService = estabelecimentoService;
            this.pessoaService = pessoaService;
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        // GET: EstabelecimentoController
        public ActionResult Index()
        {
            var listaEstabelecimentos = estabelecimentoService.GetAll();
            var listaEstabelecimentoViewModel = listaEstabelecimentos.ToViewModel();
            return View(listaEstabelecimentoViewModel);
        }

        // GET: EstabelecimentoController/Details/5
        public ActionResult Details(uint id)
        {
            var estabelecimento = estabelecimentoService.Get(id);
            var estabelecimentoViewModel = estabelecimento != null ? EstabelecimentoMapper.ToViewModel(estabelecimento) : new EstabelecimentoViewModel();
            return View(estabelecimentoViewModel);
        }

        // GET: EstabelecimentoController/Create
        public ActionResult Create()
        {
            var estabelecimentoViewModel = new EstabelecimentoViewModel();
            return View(estabelecimentoViewModel);
        }

        // POST: EstabelecimentoController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(EstabelecimentoViewModel estabelecimentoViewModel)
        {
            if (ModelState.IsValid)
            {
                var pessoa = pessoaService.GetAll().FirstOrDefault();
                if (pessoa == null)
                {
                    ModelState.AddModelError(string.Empty, "NÃ£o existe nenhuma Pessoa cadastrada no banco de dados para vincular provisoriamente ao estabelecimento. Cadastre pelo menos uma pessoa primeiro.");
                    return View(estabelecimentoViewModel);
                }

                var estabelecimento = EstabelecimentoMapper.ToEntity(estabelecimentoViewModel);
                estabelecimento.IdPessoa = pessoa.Id;

                if (string.IsNullOrWhiteSpace(pessoa.IdIdentity))
                {
                    ModelState.AddModelError(string.Empty, "A Pessoa responsável pelo estabelecimento não possui uma conta Identity vinculada.");
                    return View(estabelecimentoViewModel);
                }

                var usuario = userManager.FindByIdAsync(pessoa.IdIdentity).GetAwaiter().GetResult();
                if (usuario == null)
                {
                    ModelState.AddModelError(string.Empty, "Não foi encontrada a conta Identity vinculada à Pessoa responsável pelo estabelecimento.");
                    return View(estabelecimentoViewModel);
                }

                estabelecimentoService.Create(estabelecimento);

                if (!userManager.IsInRoleAsync(usuario, "Administrador").GetAwaiter().GetResult())
                {
                    var resultadoRole = userManager.AddToRoleAsync(usuario, "Administrador").GetAwaiter().GetResult();
                    if (!resultadoRole.Succeeded)
                    {
                        var erros = string.Join("; ", resultadoRole.Errors.Select(erro => erro.Description));
                        throw new InvalidOperationException(
                            $"O estabelecimento foi criado, mas não foi possível atribuir a role Administrador: {erros}");
                    }

                    if (userManager.GetUserId(User) == usuario.Id)
                    {
                        signInManager.RefreshSignInAsync(usuario).GetAwaiter().GetResult();
                    }
                }

                return RedirectToAction(nameof(Index));
            }
            return View(estabelecimentoViewModel);
        }

        // GET: EstabelecimentoController/Edit/5
        public ActionResult Edit(uint id)
        {
            var estabelecimento = estabelecimentoService.Get(id);
            var estabelecimentoViewModel = estabelecimento != null ? EstabelecimentoMapper.ToViewModel(estabelecimento) : new EstabelecimentoViewModel();
            return View(estabelecimentoViewModel);
        }

        // POST: EstabelecimentoController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(EstabelecimentoViewModel estabelecimentoViewModel)
        {
            if (ModelState.IsValid)
            {
                var estabelecimento = EstabelecimentoMapper.ToEntity(estabelecimentoViewModel);
                if (estabelecimento.IdPessoa == 0)
                {
                    var pessoa = pessoaService.GetAll().FirstOrDefault();
                    if (pessoa != null)
                    {
                        estabelecimento.IdPessoa = pessoa.Id;
                    }
                }
                estabelecimentoService.Edit(estabelecimento);
                return RedirectToAction(nameof(Index));
            }
            return View(estabelecimentoViewModel);
        }

        // GET: EstabelecimentoController/Delete/5
        public ActionResult Delete(uint id)
        {
            var estabelecimento = estabelecimentoService.Get(id);
            var estabelecimentoViewModel = estabelecimento != null ? EstabelecimentoMapper.ToViewModel(estabelecimento) : new EstabelecimentoViewModel();
            return View(estabelecimentoViewModel);
        }

        // POST: EstabelecimentoController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(EstabelecimentoViewModel estabelecimentoViewModel)
        {
            estabelecimentoService.Delete(estabelecimentoViewModel.Id);
            return RedirectToAction(nameof(Index));
        }
    }
}
