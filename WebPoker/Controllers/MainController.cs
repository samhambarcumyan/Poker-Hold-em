using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebPoker.Models;
using WebPoker.PostRecord;
using WebPoker.Repository;
using WebPoker.RepositoryInterfaces;
using Microsoft.AspNetCore.Authorization;
using WebPoker.HttpRequests;
namespace WebPoker.Controllers
{
    [Route("api/player")]
    [ApiController]
    [Authorize]
    public class MainController : ControllerBase
    {
        private readonly IRepositoryReader<PlayerResponse> _reader;
        private readonly IPlayerCreator _creator;
        private readonly IPlayerUpdater _updater;
        private readonly IPlayerDeleter _deleter;
        private readonly IPlayerFounder _founder;

        public MainController(
            IRepositoryReader<PlayerResponse> reader,
            IPlayerCreator creator,
            IPlayerUpdater updater,
            IPlayerFounder founder,
            IPlayerDeleter deleter)
        {
            _reader = reader;
            _creator = creator;
            _updater = updater;
            _deleter = deleter;
            _founder = founder;
        }

        [HttpGet]
        public async Task<IActionResult> GetPlayers()
        {
            var players = await _reader.GetAllAsync();
            return Ok(players);
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> SignUp([FromBody] Request request)
        {
            if (string.IsNullOrWhiteSpace(request.Nickname) ||
                string.IsNullOrWhiteSpace(request.Password))
                    return BadRequest("Invalid Nickname or Password");
            
            if (await _founder.FindByNicknameAsync(request.Nickname.Trim()) is not null)
                return BadRequest("Nickname already exists.");

            var player = new Player
            {
                Nickname = request.Nickname.Trim()
            };

            var hasher = new PasswordHasher<Player>();
            player.Password = hasher.HashPassword(player, request.Password);

            var createdPlayer = await _creator.CreateAsync(player);
            return StatusCode(StatusCodes.Status201Created, createdPlayer);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeletePlayer(int id, [FromServices] WebPoker.Gameplay.TableSession table)
        {
            if (id != CurrentPlayerId) return Forbid();

            await table.Gate.WaitAsync();
            try
            {
                if (table.Current.HasPlayer(id)) return Conflict("Leave the table before deleting your account.");
                if (!await _deleter.DeleteAsync(id)) return NotFound();
            }
            finally { table.Gate.Release(); }

            await HttpContext.SignOutAsync();
            return NoContent();
        }

        [HttpPatch("{id:int}/nickname")]
        public async Task<IActionResult> ChangeNickname(
            [FromRoute] int id,
            [FromBody] NickNameChangeRequest request)
        {
            if (id != CurrentPlayerId) return Forbid();

            if (string.IsNullOrWhiteSpace(request.NewNickname))
                return BadRequest("Enter a nickname.");

            var player = await _updater.FindForUpdateAsync(id);
            if (player is null)
                return NotFound();

            var existing = await _founder.FindByNicknameAsync(request.NewNickname.Trim());
            if (existing is not null && existing.Id != id)
                return BadRequest("Nickname already exists.");

            player.Nickname = request.NewNickname.Trim();
            await _updater.SaveChangesAsync();

            return NoContent();
        }

        
        [HttpPatch("{id:int}/password")]
        public async Task<IActionResult> ChangePassword(
            [FromRoute] int id,
            [FromBody] PasswordChangeRequest request)
        {
            if (id != CurrentPlayerId) return Forbid();

            if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
                string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest("Enter both the current and new passwords.");

            var player = await _updater.FindForUpdateAsync(id);
            if (player is null)
                return NotFound();

            var hasher = new PasswordHasher<Player>();
            var storedHash = player.Password;

            if (string.IsNullOrEmpty(storedHash) ||
                hasher.VerifyHashedPassword(player, storedHash, request.CurrentPassword)
                    == PasswordVerificationResult.Failed)
                return BadRequest("Invalid password");

            player.Password = hasher.HashPassword(player, request.NewPassword);
            await _updater.SaveChangesAsync();

            return NoContent();
        }

        private int? CurrentPlayerId => int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        [HttpGet("me")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Me([FromServices] IWebHostEnvironment environment)
        {
            if (CurrentPlayerId is not int id) return Unauthorized();
            var player = await _updater.FindForUpdateAsync(id);
            if (player is null || player.AccountStatus == AccountStatus.Blocked)
            {
                await HttpContext.SignOutAsync();
                return Unauthorized();
            }
            return Ok(new
            {
                player.Id, player.Nickname, player.Balance,
                DepositsEnabled = environment.IsDevelopment(),
                Points = player.Points.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Rating = player.Raiting,
                player.Wins,
                AccountStatus = player.AccountStatus.ToString()
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> LogOut()
        {
            await HttpContext.SignOutAsync();
            return NoContent();
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> LogIn([FromBody] LogInRequest request)
        {
            var player = await _founder.FindByNicknameAsync(request.Nickname.Trim());
            if (player is null || string.IsNullOrEmpty(player.Password))
                return Unauthorized("Invalid nickname or password.");

            var hasher = new PasswordHasher<Player>();
            if (hasher.VerifyHashedPassword(player, player.Password, request.Password)
                == PasswordVerificationResult.Failed)
                return Unauthorized("Invalid nickname or password.");

            if (player.AccountStatus == AccountStatus.Blocked)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account is blocked. Please contact support.");

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, player.Id.ToString())],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
            return Ok(new PlayerResponse(player.Id, player.Nickname, player.Balance));
        }
    }
}
