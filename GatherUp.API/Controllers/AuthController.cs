using GatherUp.BL;
using GatherUp.Core.DO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GatherUp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly PersonService _personService;
        private readonly IConfiguration _config;

        public AuthController(PersonService personService, IConfiguration config)
        {
            _personService = personService;
            _config = config;
        }

        // POST api/auth/login
        [AllowAnonymous]
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest req)
        {
            var manager = _personService.TryLoginManager(req.Email, req.Password);
            if (manager != null)
            {
                var token = GenerateManagerToken(manager);
                return Ok(new { token, name = manager.Name, role = "Manager" });
            }
            var participant = _personService.TryLoginParticipant(req.Email, req.Password);
            if (participant != null)
            {
                var token = GenerateParticipantToken(participant);
                return Ok(new { token, name = participant.Name, role = "Participant" });
            }
            return Unauthorized(new { error = "פרטים שגויים" });
        }

        // POST api/auth/register  [AllowAnonymous]
        [AllowAnonymous]
        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterRequest req)
        {
            var manager = _personService.Register(req.Name, req.Email, req.Password);
            return CreatedAtAction(nameof(Login), new { id = manager.Id }, new { manager.Id, manager.Name, manager.Email });
        }

        private string GenerateManagerToken(EventManager manager)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, manager.Id.ToString()),
                new Claim(ClaimTypes.Name, manager.Name),
                new Claim(ClaimTypes.Email, manager.Email),
                new Claim(ClaimTypes.Role, "Manager")
            };
            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(double.Parse(_config["Jwt:ExpiresHours"]!)),
                signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateParticipantToken(Participant participant)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, participant.Id.ToString()),
                new Claim(ClaimTypes.Name, participant.Name),
                new Claim(ClaimTypes.Email, participant.Email),
                new Claim(ClaimTypes.Role, "Participant")
            };
            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(double.Parse(_config["Jwt:ExpiresHours"]!)),
                signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public record LoginRequest(string Email, string Password);
    public record RegisterRequest(string Name, string Email, string Password);
}
