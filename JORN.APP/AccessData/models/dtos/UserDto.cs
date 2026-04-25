using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JORN.APP.AccessData.models.dtos;
    public class UserDto {
        public string Email { get; set; }

        public string PasswordHash { get; set; }
    }
