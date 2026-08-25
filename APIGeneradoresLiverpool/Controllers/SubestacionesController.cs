using APIGeneradoresLiverpool.Infraestructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace APIGeneradoresLiverpool.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubestacionesController : ControllerBase
    {
        private readonly ISubestacionService _subestacionService;
        public SubestacionesController(ISubestacionService subestacionService)
        {
            _subestacionService = subestacionService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var resultado = await _subestacionService.ObtenerSubestaciones();

            return Ok(resultado);
        }
    }
}
