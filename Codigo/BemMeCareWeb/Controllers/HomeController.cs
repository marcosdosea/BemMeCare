using BemMeCareWeb.Models;
using Core.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace BemMeCareWeb.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        public const string SessionKeyUserName = "UserName";
        public const string SessionKeyUserRoles = "UserRoles";

        private readonly UserManager<UsuarioIdentity>? _userManager;

        public HomeController(UserManager<UsuarioIdentity>? userManager = null)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            if (_userManager != null && HttpContext?.Session != null)
            {
                var usuario = await _userManager.GetUserAsync(User);
                var userName = usuario?.UserName ?? User.Identity?.Name ?? "Convidado";
                var roles = usuario is not null ? await _userManager.GetRolesAsync(usuario) : new List<string>();
                var rolesString = string.Join(", ", roles);

                if (string.IsNullOrEmpty(HttpContext.Session.GetString(SessionKeyUserName)))
                {
                    HttpContext.Session.SetString(SessionKeyUserName, userName);
                }

                if (string.IsNullOrEmpty(HttpContext.Session.GetString(SessionKeyUserRoles)))
                {
                    HttpContext.Session.SetString(SessionKeyUserRoles, rolesString);
                }
            }

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
