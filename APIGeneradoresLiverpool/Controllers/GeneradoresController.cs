using APIGeneradoresLiverpool.Infraestructure;
using APIGeneradoresLiverpool.Models;
using APIGeneradoresLiverpool.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace APIGeneradoresLiverpool.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GeneradoresController : ControllerBase
    {
        private readonly IGeneradoresService _generadoresService;
        public GeneradoresController(IGeneradoresService generadoresService)
        {
            _generadoresService = generadoresService;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerGeneradoresConSubId(int SubId)
        {
            var resultado = await _generadoresService.ObtenerGeneradoresConSubestacionId(SubId);

            return Ok(resultado);
        }

        [HttpPost]
        public async Task<IActionResult> Crear(GeneradorDTO generador)
        {
            var resultado = await _generadoresService.Create(generador);
            return Ok(resultado);
        }
    }
}
