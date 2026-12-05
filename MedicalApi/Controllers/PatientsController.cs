
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalApi.Models;
using MedicalApi.Data;

namespace MedicalApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PatientsController : ControllerBase
    {
        private readonly MedicalDbContext _context;

        public PatientsController(MedicalDbContext context)
        {
            _context = context;
        }

        // Получить всех пациентов
        [HttpGet]
        [ProducesResponseType(typeof(List<Patient>), 200)]
        public async Task<ActionResult<List<Patient>>> GetAll()
        {
            return await _context.Patients.ToListAsync();
        }

        // Получить пациента по ID
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Patient), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Patient>> GetById(int id)
        {
            Patient? patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == id);

            if (patient == null)
                return NotFound();

            return patient;
        }

        // Добавить пациента
        [HttpPost]
        [ProducesResponseType(typeof(Patient), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Patient>> Create(Patient patient)
        {
            if (!IsPatientValid(patient))
                return BadRequest("Имя пациента не должно быть пустым, а дата рождения не может быть в будущем.");

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = patient.Id },
                patient
            );
        }

        // Изменить пациента
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(Patient), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Patient>> Update(int id, Patient updatedPatient)
        {
            Patient? patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == id);

            if (patient == null)
                return NotFound();

            if (!IsPatientValid(updatedPatient))
                return BadRequest("Имя пациента не должно быть пустым, а дата рождения не может быть в будущем.");

            patient.Name = updatedPatient.Name;
            patient.BirthDate = updatedPatient.BirthDate;
            patient.Phone = updatedPatient.Phone;
            patient.Address = updatedPatient.Address;

            await _context.SaveChangesAsync();

            return Ok(patient);
        }

        // Удалить пациента
        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Delete(int id)
        {
            Patient? patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == id);

            if (patient == null)
                return NotFound();

            _context.Patients.Remove(patient);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Получить справки конкретного пациента
        [HttpGet("{id}/spravki")]
        [ProducesResponseType(typeof(List<Spravka>), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<List<Spravka>>> GetPatientSpravki(int id)
        {
            bool patientExists = await _context.Patients
                .AnyAsync(p => p.Id == id);

            if (!patientExists)
                return NotFound("Пациент не найден.");

            List<Spravka> spravki = await _context.Spravki
                .Where(s => s.PatientId == id)
                .ToListAsync();

            return Ok(spravki);
        }

        // Проверка данных пациента
        private bool IsPatientValid(Patient patient)
        {
            if (string.IsNullOrWhiteSpace(patient.Name))
                return false;

            if (patient.BirthDate > DateTime.Now)
                return false;

            return true;
        }
    }
}
