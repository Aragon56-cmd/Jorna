using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using JORN.APP.AccessData.models.dtos;

namespace JORN.APP.AccessData.models.validator;
    public class RequiredIfAttribute
    {
        public class inicio_login : AbstractValidator<UserDto> {
            public inicio_login() {
                RuleSet("login_inicio_Sesion", () =>
                {
                    RuleFor(x => x.Email)
                        .Cascade(CascadeMode.Stop)
                        .NotNull().WithMessage("Ingresa tu correo electrónico para continuar")
                        .NotEmpty().WithMessage("Ingresa tu correo electrónico para continuar")
                        .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("El correo no puede contener solo espacios")
                        .EmailAddress().WithMessage("Ingresa un formato de correo válido (jornalero_596@dominio.com)");
                    RuleFor(x => x.PasswordHash).Cascade(CascadeMode.Stop)
                        .NotNull().WithMessage("Ingresa una contraseña para continuar")
                        .NotEmpty().WithMessage("Ingresa una contraseña para continuar")
                        .Must(x => !x.Contains(" ")).WithMessage("La contraseña no puede contener espacios");
                });
            }
        } 

         public class code_validation : AbstractValidator<Confirm2FaDto> {
             public code_validation() {
                   RuleSet("code_validation_request", () => {
                 
                    RuleFor(x => x.Code)
                    .Cascade(CascadeMode.Stop)
                    .NotNull().WithMessage("Ingresa un código válido de 6 posiciones para continuar")
                    .NotEmpty().WithMessage("Ingresa un código válido de 6 posiciones para continuar")
                    .Length(6).WithMessage("El código debe tener exactamente 6 dígitos")
                    .Matches(@"^[0-9]+$").WithMessage("El código solo puede contener números")
                    .Must(x => !x.Contains(" ")).WithMessage("El código no puede contener espacios");
                });
            }
        }


   
    }
