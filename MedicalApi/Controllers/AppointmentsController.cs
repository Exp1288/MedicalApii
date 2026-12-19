using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalApi.Models;
using MedicalApi.Data;
using Microsoft.AspNetCore.Authorization;

namespace MedicalApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AppointmentsController : ControllerBase
    {
        private readonly MedicalDbContext _context;

        public AppointmentsController(MedicalDbContext context)
        {
            _context = context;
        }

        // Получить все записи
        [HttpGet]
        [ProducesResponseType(typeof(List<Appointment>), 200)]
        public async Task<ActionResult<List<Appointment>>> GetAll()
        {
            return await _context.Appointments.ToListAsync();
        }

        // Найти записи по имени врача
        [HttpGet("search")]
        [ProducesResponseType(typeof(List<Appointment>), 200)]
        public async Task<ActionResult<List<Appointment>>> Search(string doctorName)
        {
            List<Appointment> result = await _context.Appointments
                .Where(a => a.DoctorName.ToLower()
                    .Contains(doctorName.ToLower()))
                .ToListAsync();

            return Ok(result);
        }

        // Получить запись по ID
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Appointment), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Appointment>> GetById(int id)
        {
            Appointment? appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            return appointment;
        }

        // Создать запись
        [HttpPost]
        [ProducesResponseType(typeof(Appointment), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Appointment>> Create(Appointment appointment)
        {
            appointment.AppointmentDate = DateTime.SpecifyKind(
                appointment.AppointmentDate,
                DateTimeKind.Utc
            );

            if (!IsAppointmentValid(appointment))
                return BadRequest("Проверьте данные записи. Имя врача не должно быть пустым, дата должна быть в будущем, а ID пациента должен быть положительным.");

            bool patientExists = await _context.Patients
                .AnyAsync(p => p.Id == appointment.PatientId);

            if (!patientExists)
                return BadRequest("Пациент не существует.");

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = appointment.Id },
                appointment
            );
        }

        // Изменить запись
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(Appointment), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Appointment>> Update(
            int id,
            Appointment updatedAppointment)
        {
            Appointment? appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            updatedAppointment.AppointmentDate = DateTime.SpecifyKind(
                updatedAppointment.AppointmentDate,
                DateTimeKind.Utc
            );

            if (!IsAppointmentValid(updatedAppointment))
                return BadRequest("Проверьте данные записи. Имя врача не должно быть пустым, дата должна быть в будущем, а ID пациента должен быть положительным.");

            bool patientExists = await _context.Patients
                .AnyAsync(p => p.Id == updatedAppointment.PatientId);

            if (!patientExists)
                return BadRequest("Пациент не существует.");

            appointment.PatientId = updatedAppointment.PatientId;
            appointment.DoctorName = updatedAppointment.DoctorName;
            appointment.AppointmentDate = updatedAppointment.AppointmentDate;
            appointment.Description = updatedAppointment.Description;

            await _context.SaveChangesAsync();

            return Ok(appointment);
        }

        // Удалить запись
        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Delete(int id)
        {
            Appointment? appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Проверка данных записи
        private bool IsAppointmentValid(Appointment appointment)
        {
            if (string.IsNullOrWhiteSpace(appointment.DoctorName))
                return false;

            if (appointment.AppointmentDate <= DateTime.UtcNow)
                return false;

            if (appointment.PatientId <= 0)
                return false;

            return true;
        }
    }
}
