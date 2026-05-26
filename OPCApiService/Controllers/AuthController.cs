using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPCApiService.DTOs;
using OPCApiService.Services;

namespace OPCApiService.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly UserService _users;
        private readonly JwtService _jwt;

        public AuthController(UserService users, JwtService jwt)
        {
            _users = users;
            _jwt = jwt;
        }

        // 1) REGISTER
        /// <summary>
        /// ลงทะเบียนผู้ใช้งานใหม่
        /// </summary>
        /// <param name="req">ข้อมูล Username และ Password</param>
        /// <returns>ผลลัพธ์การลงทะเบียน</returns>
        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
                return BadRequest("Username and Password are required.");

            if (_users.UserExists(req.Username))
                return Conflict("Username already exists.");

            _users.Register(req.Username, req.Password);

            return Ok(new { success = true });
        }

        // 2) LOGIN (ยังไม่มี channel)
        /// <summary>
        /// เข้าสู่ระบบเพื่อรับ JWT Token
        /// </summary>
        /// <param name="req">ข้อมูล Username และ Password</param>
        /// <returns>JWT Token และชื่อผู้ใช้งาน</returns>
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest req)
        {
            if (!_users.ValidateUser(req.Username, req.Password))
                return Unauthorized("Invalid username or password");

            // still no channel assigned
            string token = _jwt.CreateToken(req.Username);

            return Ok(new { token, username = req.Username });
        }

    }
}
