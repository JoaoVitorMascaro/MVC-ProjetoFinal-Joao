using Microsoft.AspNetCore.Mvc;
using ProjetoFinal.Models;
using System.Diagnostics;

namespace ProjetoFinal.Controllers
{
    public class HomeController : Controller
    {
        // Página inicial da loja
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Privacy() => View();

        public IActionResult Sobre() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
