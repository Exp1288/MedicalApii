
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalApi.Models;
using MedicalApi.Data;

namespace MedicalApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SpravkaTypesController : ControllerBase
    {
        private readonly MedicalDbContext _context;

        public SpravkaTypesController(MedicalDbContext context)
        {
            _context = context;
        }

        // Получить все виды справок
        [HttpGet]
        [ProducesResponseType(typeof(List<SpravkaType>), 200)]
        public async Task<ActionResult<List<SpravkaType>>> GetAll()
        {
            return await _context.SpravkaTypes.ToListAsync();
        }

        // Получить вид справки по ID
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(SpravkaType), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<SpravkaType>> GetById(int id)
        {
            SpravkaType? type = await _context.SpravkaTypes
                .FirstOrDefaultAsync(t => t.Id == id);

            if (type == null)
                return NotFound();

            return type;
        }

        // Добавить новый вид справки
        [HttpPost]
        [ProducesResponseType(typeof(SpravkaType), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<SpravkaType>> Create(SpravkaType type)
        {
            if (!IsTypeValid(type))
                return BadRequest("Название не должно быть пустым, а цена должна быть больше нуля.");

            _context.SpravkaTypes.Add(type);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = type.Id },
                type
            );
        }

        // Изменить вид справки
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(SpravkaType), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<SpravkaType>> Update(int id, SpravkaType updatedType)
        {
            SpravkaType? type = await _context.SpravkaTypes
                .FirstOrDefaultAsync(t => t.Id == id);

            if (type == null)
                return NotFound();

            if (!IsTypeValid(updatedType))
                return BadRequest("Название не должно быть пустым, а цена должна быть больше нуля.");

            type.Name = updatedType.Name;
            type.Price = updatedType.Price;
            type.Description = updatedType.Description;

            await _context.SaveChangesAsync();

            return Ok(type);
        }

        // Удалить вид справки
        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Delete(int id)
        {
            SpravkaType? type = await _context.SpravkaTypes
                .FirstOrDefaultAsync(t => t.Id == id);

            if (type == null)
                return NotFound();

            _context.SpravkaTypes.Remove(type);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Проверка данных вида справки
        private bool IsTypeValid(SpravkaType type)
        {
            if (string.IsNullOrWhiteSpace(type.Name))
                return false;

            if (type.Price <= 0)
                return false;

            return true;
        }
    }
}
