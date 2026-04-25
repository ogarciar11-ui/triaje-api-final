using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class PacientesController : ControllerBase
{
    private readonly AppDbContext _context;

    private static readonly string[] medicosValidos =
    {
        "MED-1010", "MED-2020", "MED-3030", "MED-4040", "MED-5050"
    };

    public PacientesController(AppDbContext context)
    {
        _context = context;
    }

    // 🔹 POST
    [HttpPost]
    public async Task<IActionResult> Post(Paciente paciente)
    {
        // ❌ No permitir ID
        if (!string.IsNullOrEmpty(paciente.id))
            return BadRequest("El ID no debe enviarse");

        // 🔐 Validar médico
        if (!medicosValidos.Contains(paciente.medico_responsable))
            return Unauthorized("Médico no autorizado");

        // 🚨 Validar límite de críticos
        if (paciente.gravedad == 5 && paciente.estado == "En espera")
        {
            int count = await _context.Pacientes
                .CountAsync(p => p.gravedad == 5 && p.estado == "En espera");

            if (count >= 5)
                return BadRequest("Capacidad máxima alcanzada. Redirección inmediata a otro hospital sugerida");
        }

        // 🔢 Generar ID PAC-2026-XXX
        var ultimo = await _context.Pacientes
            .OrderByDescending(p => p.id)
            .FirstOrDefaultAsync();

        int numero = 1;

        if (ultimo != null)
        {
            var partes = ultimo.id.Split('-');
            numero = int.Parse(partes[2]) + 1;
        }

        paciente.id = $"PAC-2026-{numero.ToString("D3")}";

        _context.Pacientes.Add(paciente);
        await _context.SaveChangesAsync();

        return Created("", paciente);
    }

    // 🔹 GET (ordenamiento manual)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Paciente>>> Get()
    {
        var lista = await _context.Pacientes.ToListAsync();

        for (int i = 0; i < lista.Count - 1; i++)
        {
            for (int j = 0; j < lista.Count - i - 1; j++)
            {
                if (lista[j].gravedad < lista[j + 1].gravedad)
                {
                    var temp = lista[j];
                    lista[j] = lista[j + 1];
                    lista[j + 1] = temp;
                }
            }
        }

        return lista;
    }

    // 🔹 PUT
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, Paciente paciente)
    {
        var existente = await _context.Pacientes.FindAsync(id);

        if (existente == null)
            return NotFound();

        existente.nombre = paciente.nombre;
        existente.gravedad = paciente.gravedad;
        existente.estado = paciente.estado;
        existente.medico_responsable = paciente.medico_responsable;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}