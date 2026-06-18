using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vespera.Api.DTOs;
using Vespera.Core.Entities;
using Vespera.Infrastructure.Data;

namespace Vespera.Api.Controllers
{
    [ApiController]
    [Route("api/applications")]
    public class ApplicationsController : ControllerBase
    {
        private readonly VesperaDbContext _context;

        public ApplicationsController(VesperaDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Registers a new downstream sub-app in the Vespera platform registry.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterApplicationRequest request)
        {
            // Fail fast if payload state validation fails
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Enforce a strict uniqueness constraint to avoid messy redundant data entry loops
            var exists = await _context.Applications
                .AnyAsync(a => a.Name.ToLower() == request.Name.ToLower());

            if (exists)
            {
                return Conflict(new { message = $"An application named '{request.Name}' is already registered in the ecosystem." });
            }

            // Map DTO directly onto our decoupled Vespera.Core domain object model
            var newApplication = new Application
            {
                Id = Guid.NewGuid(), // Generate deterministic cluster identity keys
                Name = request.Name,
                Category = request.Category
            };

            _context.Applications.Add(newApplication);
            await _context.SaveChangesAsync();

            // Return 201 Created status containing the full persistent model payload back to the client
            return CreatedAtAction(nameof(GetById), new { id = newApplication.Id }, newApplication);
        }

        /// <summary>
        /// Retrieves an application registry tracking card by its unique system ID.
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var application = await _context.Applications.FindAsync(id);

            if (application == null)
            {
                return NotFound(new { message = $"No application found matching the identifier '{id}'." });
            }

            return Ok(application);
        }

        /// <summary>
        /// Lists all downstream apps registered across the ecosystem.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var apps = await _context.Applications
                .OrderBy(a => a.Category)
                .ThenBy(a => a.Name)
                .ToListAsync();

            return Ok(apps);
        }
    }
}