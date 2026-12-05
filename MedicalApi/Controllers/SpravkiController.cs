
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalApi.Models;
using MedicalApi.Data;

namespace MedicalApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SpravkiController : ControllerBase
    {
        private readonly MedicalDbContext _context;

        public SpravkiController(MedicalDbContext context)
        {
            _context = context;
        }

        // Получить все справки
        [HttpGet]
        [ProducesResponseType(typeof(List<Spravka>), 200)]
        public async Task<ActionResult<List<Spravka>>> GetAll()
        {
            return await _context.Spravki.ToListAsync();
        }

        // Получить справку по ID
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Spravka), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Spravka>> GetById(int id)
        {
            Spravka? spravka = await _context.Spravki
                .FirstOrDefaultAsync(s => s.Id == id);

            if (spravka == null)
                return NotFound();

            return spravka;
        }

        // Добавить справку
        [HttpPost]
        [ProducesResponseType(typeof(Spravka), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Spravka>> Create(Spravka spravka)
        {
            bool patientExists = await _context.Patients
                .AnyAsync(p => p.Id == spravka.PatientId);

            if (!patientExists)
                return BadRequest("Пациент не существует.");

            SpravkaType? type = await _context.SpravkaTypes
                .FirstOrDefaultAsync(t => t.Id == spravka.SpravkaTypeId);

            if (type == null)
                return BadRequest("Вид справки не существует.");

            spravka.Name = type.Name;
            spravka.Price = type.Price;

            _context.Spravki.Add(spravka);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = spravka.Id },
                spravka
            );
        }

        // Редактировать справку
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(Spravka), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Spravka>> Update(int id, Spravka updatedSpravka)
        {
            Spravka? spravka = await _context.Spravki
                .FirstOrDefaultAsync(s => s.Id == id);

            if (spravka == null)
                return NotFound();

            bool patientExists = await _context.Patients
                .AnyAsync(p => p.Id == updatedSpravka.PatientId);

            if (!patientExists)
                return BadRequest("Пациент не существует.");

            SpravkaType? type = await _context.SpravkaTypes
                .FirstOrDefaultAsync(t => t.Id == updatedSpravka.SpravkaTypeId);

            if (type == null)
                return BadRequest("Вид справки не существует.");

            spravka.PatientId = updatedSpravka.PatientId;
            spravka.SpravkaTypeId = updatedSpravka.SpravkaTypeId;
            spravka.Name = type.Name;
            spravka.Price = type.Price;

            await _context.SaveChangesAsync();

            return Ok(spravka);
        }

        // Удалить справку
        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Delete(int id)
        {
            Spravka? spravka = await _context.Spravki
                .FirstOrDefaultAsync(s => s.Id == id);

            if (spravka == null)
                return NotFound();

            _context.Spravki.Remove(spravka);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
