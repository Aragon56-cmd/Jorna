using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JORN.APP.Exceptions;


        public class RespuestaApi<T> {
            public bool Exito { get; set; }
            public int Codigo { get; set; }
            public string Mensaje { get; set; }
            public T? Datos { get; set; } 
            public bool Estatus { get; set; }
            public int IdProceso { get; set; }
            public int TotalRegistros { get; set; } 
            public int TotalPaginas { get; set; } 
            public int PaginaActual { get; set; }


            public RespuestaApi(T datos, string mensaje = "Operación exitosa")
            {
                Exito = true;
                Codigo = 200;
                Mensaje = mensaje;
                Datos = datos;
            }
            public RespuestaApi(int id ,bool estatus, string mensaje = "Operación exitosa")
            {
                Exito = true;
                Codigo = 200;
                Mensaje = mensaje;
                Estatus = estatus;
                IdProceso = id;
            }
            public RespuestaApi(T datos, int totalRegistros, int totalPaginas, int paginaActual, string mensaje = "Operación exitosa")
            {
                Exito = true;
                Codigo = 200;
                Mensaje = mensaje;
                Datos = datos;
                TotalRegistros = totalRegistros;
                TotalPaginas = totalPaginas;
                PaginaActual = paginaActual;
            }

            public RespuestaApi(int codigo, string mensaje)
            {
                Exito = false;
                Codigo = codigo;
                Mensaje = mensaje;
                Datos = default; 
            }

            public RespuestaApi(int codigo, T? datos , string mensaje)
            {
                
                Exito = false;  // 400 o 401
                Codigo = codigo;
                Mensaje = mensaje;
                Datos = datos; 
            }


    }
//