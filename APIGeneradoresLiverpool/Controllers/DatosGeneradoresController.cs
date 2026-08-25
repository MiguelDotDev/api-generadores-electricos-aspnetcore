using APIGeneradoresLiverpool.Infraestructure;
using APIGeneradoresLiverpool.Models;
using APIGeneradoresLiverpool.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace APIGeneradoresLiverpool.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DatosGeneradoresController : ControllerBase
    {
        private readonly IDatosGeneradorService _datosGeneradorService;
        public DatosGeneradoresController(IDatosGeneradorService datosGeneradorService)
        {
            _datosGeneradorService = datosGeneradorService;
        }

        [HttpPost]
        public async Task<IActionResult> Crear(DatosGeneradorDTO datos)
        {
            var resultado = await _datosGeneradorService.Create(datos);
            return Ok(resultado);
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerDatosGeneradorConID(int Id)
        {
            var resultado = await _datosGeneradorService.ObtenerDatosGenerador(Id);

            return Ok(resultado);
        }

    }
}
