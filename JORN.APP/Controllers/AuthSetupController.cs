using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using JORN.APP.AccessData.models.models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using QRCoder;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using JORN.APP.AccessData.models.dtos;
using JORN.APP.services;
using Polly.Registry;
using Microsoft.AspNetCore.RateLimiting;
using static JORN.APP.AccessData.models.validator.RequiredIfAttribute;
using FluentValidation;
using JORN.APP.Exceptions;

namespace JORN.APP.Controllers;


    [ApiController]
    [Route("api/[controller]")]
    public class AuthSetupController : ControllerBase  {
        private readonly ILogger<AuthSetupController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly UrlEncoder _urlEncoder;
        private readonly IAuthService _auth;
        private readonly ResiliencePipelineProvider<string> _pipelineProvider;


        public AuthSetupController(ILogger<AuthSetupController> logger ,RoleManager<IdentityRole<int>> roleManager, ResiliencePipelineProvider<string> pipelineProvider,
         UserManager<ApplicationUser> userManager, UrlEncoder urlEncoder , IAuthService auth, SignInManager<ApplicationUser> signInManager)
        {
            _logger = logger;
            _userManager = userManager;
            _urlEncoder = urlEncoder;
            _roleManager = roleManager;
            _auth = auth;
            _signInManager = signInManager;
            _pipelineProvider = pipelineProvider;
        }



        [HttpPost("create-role")]
        [Authorize(Policy = "AdminFullAccess")]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleDto request) {

            if (string.IsNullOrWhiteSpace(request.RoleName))
            {
                return BadRequest("El nombre del rol es obligatorio.");
            }

            if (string.IsNullOrWhiteSpace(request.RoleName))
            {
                return BadRequest("El nombre del rol es obligatorio.");
            }

            var roleExists = await _roleManager.RoleExistsAsync(request.RoleName);

            if (roleExists)
            {
                return BadRequest($"El rol '{request.RoleName}' ya existe.");
            }
            var role = new IdentityRole<int>
            {
                Name = request.RoleName
            };

            var result = await _roleManager.CreateAsync(role);

            if (result.Succeeded)
            {
                return Ok(new { Message = $"Rol '{request.RoleName}' creado exitosamente." });
            }
            return BadRequest(result.Errors);
        }


        // [Authorize(Policy = "AdminFullAccess")]
        [HttpPost("register")]
        public async Task<ActionResult<ApplicationUser>> Register_(RegisterUserDto request) {

            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                 return BadRequest(new { message = "Los campos no deben estar vacíos" });

             var user = await _auth.RegisterAsync(request);
             if (user is null) {
                return Conflict(new { message = "El correo del usuario ya existe o el rol no es valido " });
             }
             return Ok(new { message = "Se creo correctamente el usuario" , data = user});
        }




        [HttpPost("login")]
        [EnableRateLimiting("porIP")] 

        public async Task<ActionResult> Login(UserDto request , CancellationToken cancellationToken) {

            var _validator = new inicio_login();
            var validationResult = await _validator.ValidateAsync(request, options => options.IncludeRuleSets("login_inicio_Sesion"));

            if (!validationResult.IsValid) {
                 var erroresFormateados = validationResult.Errors.Select(e => new 
                    {
                        campo = e.PropertyName,
                        error = e.ErrorMessage
                    }).ToList();

                return BadRequest( 
                    new RespuestaApi<object>(
                        400,
                        erroresFormateados,
                     "El usuario no existe o no se encontraron tus credenciales o en su defecto son incorrectas"
                
                ));

            }

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null) return Unauthorized("Credenciales inválidas , verifica tu correo electrónico y tu contraseña para continuar");

            var result = await _signInManager.PasswordSignInAsync(
                user.Email,
                request.PasswordHash,
                isPersistent: false,
                lockoutOnFailure: true 
            );

          
            var roles = await _userManager.GetRolesAsync(user);

            _logger.LogWarning($"Usuario: {user.Email} | Roles encontrados: {string.Join(", ", roles)} | 2FA Habilitado: {user.TwoFactorEnabled}");
            _logger.LogWarning("Requiere TWO FACTOR : " + result.RequiresTwoFactor);
            _logger.LogInformation("Usuario: {Email}", user.Email);
            _logger.LogInformation("¿2FA Habilitado en BD?: {Enabled}", user.TwoFactorEnabled);
            _logger.LogInformation("Resultado Identity - Succeeded: {S}", result.Succeeded);
            _logger.LogInformation("Resultado Identity - Requires2FA: {R}", result.RequiresTwoFactor);

            if (result.RequiresTwoFactor) {
                 var tempToken = await _auth.CreateLimitedToken(user);

                 var data = new
                 {
                    code = 200,
                    status = "REQUIRES_2FA_VERIFICATION",
                    message = "¡2FA activado! Este usuario debe realizar la verificación de código a 6 dígitos",
                    token = tempToken, 
                    userEmail = user.Email,
                    roles = roles
                 };

              
                var response = new RespuestaApi<dynamic>(
                    data, 
                    "¡2FA activado! Este usuario debe realizar la verificación de código a 6 dígitos"
                );
                return Ok(response);
            }

            if (result.Succeeded) {
                bool esAdmin = roles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));

                if (esAdmin && !user.TwoFactorEnabled) {
                   var tempToken = await _auth.CreateLimitedToken(user);
                    
                    var _data = new {
                        code = 200,
                        status = "MUST_SETUP_2FA",
                        message = "Como administrador, debes configurar el 2FA para continuar , se te otorgara un acceso temporal para validar tu 2FA",
                        token = tempToken ,
                        userEmail = user.Email,
                        roles = roles
                    };
                    var _response = new RespuestaApi<dynamic>( _data,  "Como administrador, debes configurar el 2FA para continuar , se te otorgara un acceso temporal para validar tu 2FA");
                    return Ok(_response);
                }

                var token = await _auth.LoginAsync(request);

                var data = new {
                    code = 200,
                    status = "SUCCESS",
                    message = "Ingreso exitoso",
                    token = token,
                    userEmail = user.Email,
                    roles = roles
                };

                var response = new RespuestaApi<dynamic>(
                    data, 
                    "Ingresaste de manera correcta al sistema con: " + user.Email
                );
                return Ok(response);
            }
           return BadRequest( new RespuestaApi<int>(400,  "El usuario no existe o no se encontraron tus credenciales o en su defecto son incorrectas")  );
         }




        [Authorize(Policy = "FullAccess")]
        [HttpPost("refresh-token")]
        public async Task<ActionResult<TokenResponseDto>> RefreshToken(RefreshTokenRequestDto_ request) {
           var user = await _userManager.GetUserAsync(User);
           if(user == null)  return Unauthorized( new RespuestaApi<int>(401,  "El usuario no existe o no se encontraron tus credenciales")  );

           var data = new RefreshTokenRequestDto {
             UserId = user.Id,
             RefreshToken = request.RefreshToken
           };
           
            var result = await _auth.RefreshTokenAsync(data);
            var roles = await _userManager.GetRolesAsync(user);
            if (result is null || result.AccessToken is null || result.RefreshToken is null)
            {
               return Unauthorized( new RespuestaApi<dynamic>(401, 
               null,
                "El token ingresado ya no esta disponible, no existe o el tiempo de expiración cumplido su tiempo limite de acceso")  );
            }

              var _data = new {
                    code = 200,
                    status = "SUCCESS",
                    message = "Se obtuvieron de manera exitosa los datos de Token",
                    token = result,
                    userEmail = user.Email,
                    roles = roles
                };

                var response = new RespuestaApi<dynamic>(
                    _data, 
                    "Ingresaste de manera correcta al sistema con: " + user.Email
                );
                return Ok(response);
        }




        [Authorize]
        [HttpGet("setup-2fa")]
        public async Task<object> SetupTwoFactor() {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized( new RespuestaApi<int>(401,  "El token ingresado ya no esta disponible, no existe o el tiempo de expiración cumplido su tiempo limite de acceso")  );

            var roles = await _userManager.GetRolesAsync(user);
            var key = await _userManager.GetAuthenticatorKeyAsync(user);

            if (string.IsNullOrEmpty(key)) {
                await _userManager.ResetAuthenticatorKeyAsync(user);
                key = await _userManager.GetAuthenticatorKeyAsync(user);
            }

            string authenticatorUri = string.Format(
                    "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6",
                    _urlEncoder.Encode("Jorna App"),
                    _urlEncoder.Encode(user.Email!),
                    key);

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(authenticatorUri, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrCodeBytes = qrCode.GetGraphic(20);

             var _data = new {
                 QrCodeBase64 = Convert.ToBase64String(qrCodeBytes),
                 SharedKey = key 
             };

               var data = new {
                    code = 200,
                    status = "MUST_SETUP_2FA",
                    message = "¡2FA Generado! Este usuario debe realizar el escaneo del QR proporcionado y compartir sus 6 dígitos",
                    qrValidation = _data, 
                    userEmail = user.Email,
                    roles = roles
                 };

                var response = new RespuestaApi<dynamic>( data, 
                    "¡2FA Generado! Este usuario debe realizar el escaneo del QR proporcionado y compartir sus 6 dígitos"
                );

                 return Ok(response);
        }
 


        [Authorize]
        [HttpPost("confirm-2fa")]
        public async Task<IActionResult> ConfirmTwoFactor([FromBody] Confirm2FaDto model) {

           if (model == null) throw new System.Text.Json.JsonException("El cuerpo de la solicitud es nulo o tiene tipos de datos incompatibles.");
           var _validator = new code_validation();
           var validationResult = await _validator.ValidateAsync(model, options => options.IncludeRuleSets("code_validation_request"));
           if (!validationResult.IsValid)  throw new FluentValidation.ValidationException(validationResult.Errors);

            var user = await _userManager.GetUserAsync(User);
            
            if (user == null) return Unauthorized("Usuario no reconocido o sesión expirada."); 

            var isTokenValid = await _userManager.VerifyTwoFactorTokenAsync(
                user, 
                _userManager.Options.Tokens.AuthenticatorTokenProvider, 
                model.Code);

                if (isTokenValid)
                {
                    await _userManager.UpdateSecurityStampAsync(user); 
                }

            if (!isTokenValid) {
                return BadRequest(
                   new RespuestaApi<int>(
                    400,  "El código de verificación es incorrecto o ha expirado")  
                 );
                           
            }
            
            user.EmailConfirmed = true;
            
            var result = await _userManager.SetTwoFactorEnabledAsync(user, true);

            if (result.Succeeded) {
               await _userManager.UpdateSecurityStampAsync(user);
                var roles = await _userManager.GetRolesAsync(user);
                var finalToken = await _auth.LoginAsyncAlt(user);
                 

                var tokens_struct = new
                {
                    accessToken = finalToken.AccessToken , 
                    refreshToken = finalToken.RefreshToken
                };

                   var data = new {
                    code = 200,
                    status = "SUCCESS", 
                    message = "¡2FA activado! Sesión actualizada.",
                    token = tokens_struct, 
                    userEmail = user.Email,
                    roles = roles
                };

                var response = new RespuestaApi<dynamic>( data, "¡2FA activado! Sesión actualizada.: " + user.Email );
                return Ok(response);

            }

           return BadRequest( new RespuestaApi<int>(400,  "Hubo un error interno al intentar activar el 2FA")  );
        }


    }
