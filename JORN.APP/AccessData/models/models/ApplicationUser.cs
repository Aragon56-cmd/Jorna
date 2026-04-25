using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace JORN.APP.AccessData.models.models;
    public class ApplicationUser : IdentityUser<int>
    {
        // Aquí añadimos los campos adicionales que mencionaste
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        public string? refreshToken { get; set; } = "";    // Se agrega el campo refreshToken para almacenar el token de actualización generado para el usuario.

        public DateTime? refreshTokenExpiryTime { get; set; } 
    }
