using System;
using System.Globalization;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Generated key tree: no runtime hash, encoding, culture or mutable cache.
 // The game selects a numeric STBL resource; our marker identifies that table.
 public static class OFBLocalization
 {
  public const ulong LocaleKey=0x3013008BA85F41C4UL;
  public static string Locale
  {
   get { try { return StringTable.GetLocalizedString(LocaleKey)??string.Empty; } catch { return string.Empty; } }
  }
  public static bool NativeFontRequired
  {
   get { string locale=Locale;return locale.StartsWith("el-",StringComparison.Ordinal)||locale.StartsWith("zh-",StringComparison.Ordinal)||locale.StartsWith("ja-",StringComparison.Ordinal)||locale.StartsWith("ko-",StringComparison.Ordinal)||locale.StartsWith("th-",StringComparison.Ordinal); }
  }
  public static string Text(string source,params object[] arguments)
  {
   if(string.IsNullOrEmpty(source))return string.Empty;
   string template=source;ulong key=Key(source);
   if(key!=0)try{string translated=StringTable.GetLocalizedString(key);if(!string.IsNullOrEmpty(translated))template=translated;}catch{}
   if(arguments==null||arguments.Length==0)return template;
   try{return string.Format(CultureInfo.InvariantCulture,template,arguments);}
   catch(FormatException){try{return string.Format(CultureInfo.InvariantCulture,source,arguments);}catch(FormatException){return source;}}
  }
  private static ulong Key(string source)
  {
   if(string.CompareOrdinal(source,"Descuento al por mayor")<0)return Key0(source);
   if(string.CompareOrdinal(source,"Muy bien")<0)return Key1(source);
   if(string.CompareOrdinal(source,"Ser estilista")<0)return Key2(source);
   return Key3(source);
  }
  private static ulong Key0(string source)
  {
   int c;
   c=string.CompareOrdinal(source,"Calzado");
   if(c==0)return 0xD40D5C1DEE027984UL;
   if(c<0)
   {
    c=string.CompareOrdinal(source,"Asignar barman");
    if(c==0)return 0x2F2072CEE5DF8440UL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"Acuario");
     if(c==0)return 0x5C2473AC6E946B27UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Abastecer: {0}");
      if(c==0)return 0x597EB25477B1CFDDUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source," \u2014 Abierto");
       if(c==0)return 0x24E27F252F85E883UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"\nProducto deseado: {0}");
        if(c==0)return 0x329F308BD138CFB3UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"\nInter\u00e9s adicional: {0}%\nProducto: {1}");
         if(c==0)return 0xDAFD24EC4E88606EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\nHambre: {0} \u00b7 Energ\u00eda: {1}\nNecesidad social: {2}");
          if(c==0)return 0xDA516CAD690E4D68UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\nAdquirido");
           if(c==0)return 0xF1500541795E11E3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\nPresupuesto del hogar: \u00a7{0}\nFidelidad: {1} estrellas");
          if(c==0)return 0x4E32298532F4AC37UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\nM\u00e1ximo nivel obtenido");
           if(c==0)return 0x70FEDA87676E3C78UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source," \u00b7 devoluci\u00f3n \u00a7{0}");
         if(c==0)return 0x6EE486FC5A93A5C7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\nSiguiente insignia: {0} puntos");
          if(c==0)return 0xA136E277A746534AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\nSelecci\u00f3n pendiente");
           if(c==0)return 0xBBD7B6737FB47657UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source," \u00b7 precio por categor\u00eda");
          if(c==0)return 0xBD68176AC5CF3CF7UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,": encargarse del negocio");
        if(c==0)return 0x49B59EDD29E1C083UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"0 prendas en la cesta");
         if(c==0)return 0xD39519B892C0B2F5UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source," \u2014 Sin opciones compatibles");
          if(c==0)return 0x2FB7ABFE6BBE3518UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source," \u2014 Cerrado");
           if(c==0)return 0xDBC10D6AE091FDD0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,": dejar de encargarse");
          if(c==0)return 0x1B40D71999B8A833UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"15% sobre el coste mayorista");
           if(c==0)return 0xE9855B3062F714A3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Abastecer ingredientes...");
         if(c==0)return 0xEBA9E11489CC0A38UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Abandonar compra");
          if(c==0)return 0x4BF4458BFC96CF9EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,":: {0} ::");
           if(c==0)return 0xBF1E529EFF463213UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Abastecer un ingrediente");
          if(c==0)return 0xCC5FC1A7685CB798UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Absurdamente mal pagado");
       if(c==0)return 0x83414C7B92EC8ADBUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Abrir Negocio en Casa");
        if(c==0)return 0x4F9FE12D4DFCF304UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Abren Negocios");
         if(c==0)return 0x28D403BE741CECF1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Abrazar...");
          if(c==0)return 0xEBDB287C61AC7A27UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Abierto");
           if(c==0)return 0xF8714C9F59EE48D0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Abren Negocios \u00b7 Mis negocios");
          if(c==0)return 0x2BB889AEFB9201F8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Abren Negocios\n{0}");
           if(c==0)return 0x52E58CD8CA81600FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Abrir negocio en casa");
         if(c==0)return 0x4F9FE12D4DFCF304UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Abrir negocio");
          if(c==0)return 0x05AFCA442C33D218UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Abrir Negocio en solar comunitario propio");
           if(c==0)return 0xFA5621D8BD483463UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Abri\u00f3 su primer negocio");
          if(c==0)return 0x91100255EED89957UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Aceptar extras");
        if(c==0)return 0xDCCF102E4813C800UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Accesorio de negocio");
         if(c==0)return 0xD4ECFFCD5BEA3FF1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Acceso gratuito");
          if(c==0)return 0x9CCA762411BED09BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Acariciar manos");
           if(c==0)return 0x56463B5414AC42F4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Aceptar entrada \u00b7 \u00a7{0}/h");
          if(c==0)return 0x6DA757E245EA746CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Aceptar");
           if(c==0)return 0x66D3767582F7B4ACUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Activar cobro de entrada");
         if(c==0)return 0xCBB4067D7E0FA631UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Acompa\u00f1ar a la mesa");
          if(c==0)return 0x5884C2AAB8DFC482UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Aceptar las prendas seleccionadas");
           if(c==0)return 0x530AC48FCE30669EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Activar entrada de pago");
          if(c==0)return 0x4648A241B2BEDEF2UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Anciano");
      if(c==0)return 0x64DA81132CECD82DUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Ahora que domino estos procesos, me pregunto qu\u00e9 puede hacer Servo por m\u00ed.");
       if(c==0)return 0x73C4D657B27354B6UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Agotado");
        if(c==0)return 0x466BAE3B2244027FUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Administrar negocios");
         if(c==0)return 0x98ABA6C830A2F941UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ac\u00e9rcate al empleado en el negocio para cambiar su rango o encargarle la gesti\u00f3n.");
          if(c==0)return 0x226657D5AC9F69DBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Acurrucarse");
           if(c==0)return 0x79BBF92F3AF6BCEDUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Adulto");
          if(c==0)return 0x1D1A3A57B6A9D788UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Adquirir");
           if(c==0)return 0xE2C1FE75F2360EBFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Agregar capa");
         if(c==0)return 0x9B215013D7D4CDA9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Agotado \u2014 {0}");
          if(c==0)return 0xC28DD5FCCDDF50A8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Agotado \u00e2\u20ac\u201d Abren Negocios");
           if(c==0)return 0xAE647B0A43EFF69AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Agresivo");
          if(c==0)return 0x70E82A4BD3B85C3EUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Al pagar, \u00bfquieres ponerte estas prendas?");
        if(c==0)return 0x71A6B468D5FF1FFAUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Ajustar precio a todo");
         if(c==0)return 0xB1B1821A18365653UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ajustar precio");
          if(c==0)return 0xF0815D28E1DBFD2BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ajustar el precio a todo");
           if(c==0)return 0x0799830F6ACB819AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ajustar salario");
          if(c==0)return 0x89BB05D3AC62F7EAUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ajustar precio para este tipo de art\u00edculo");
           if(c==0)return 0x719A44E6C4BD58AFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Algunos de los Sims que quieres contratar ya tienen trabajo. \u00bfSeguro que quieres darles uno nuevo?");
         if(c==0)return 0xA220277D3DDBE7E0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Al por mayor 3");
          if(c==0)return 0xD1E328EF20D6104EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Al por mayor");
           if(c==0)return 0xD14C4827A7C61537UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Alternar color de ojos (ambos / independiente)");
          if(c==0)return 0x8A9F6E790939ED65UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Ascender a direcci\u00f3n");
       if(c==0)return 0x58F99CBD7AE6F066UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Aries");
        if(c==0)return 0xD1BEB5917AD65306UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Apertura");
         if(c==0)return 0x8D6495E45857BA4DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Apagar letrero");
          if(c==0)return 0x2608E85EDBF532F0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Animar");
           if(c==0)return 0x15B6442F9AE9AABBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Aqu\u00ed solo se pueden guardar ingredientes y comida preparada.");
          if(c==0)return 0x8895F1E95BA79D4FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Apertura autom\u00e1tica");
           if(c==0)return 0x23AC09556320BFFAUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Arrojar la bebida");
         if(c==0)return 0x0120BDB050026EF1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Arreglos florales");
          if(c==0)return 0xA71EF10E7745999BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Armario adquirido");
           if(c==0)return 0x993C730551E56BFFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Arrojar la comida");
          if(c==0)return 0x838126B5E12DAC02UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Asignado aqu\u00ed");
        if(c==0)return 0xB953E282A7AAA161UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Ascenso a gerente: {0}");
         if(c==0)return 0x82FD4FA00FAD093DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ascenso a gerente");
          if(c==0)return 0xC8081D4EBA5184B9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ascender a gerente");
           if(c==0)return 0xF9849A7DA288CB3CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Asignaci\u00f3n actual");
          if(c==0)return 0x24A543B66A8E2E35UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Asignar a peluquer\u00eda");
         if(c==0)return 0x672AD26F80B73A9CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Asignar DJ");
          if(c==0)return 0xE7C6F52B7D25552AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Asignar");
           if(c==0)return 0x710106047D1083BBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Asignar barista");
          if(c==0)return 0xF9916CAEF7F2A6C0UL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"A\u00f1adir una nueva capa");
     if(c==0)return 0x9B215013D7D4CDA9UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Aumentar precio");
      if(c==0)return 0xD0E42F22CE68D71DUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Asignar uniforme");
       if(c==0)return 0xEB7011F194001095UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Asignar fabricante de juguetes");
        if(c==0)return 0xFCA2CBE06C460CDAUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Asignar cocinero");
         if(c==0)return 0xA577F1738AED68E3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Asignar camarero");
          if(c==0)return 0x36D930EB3D045A15UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Asignar cajero");
           if(c==0)return 0x0FA949D57CDF2A62UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Asignar estilista...");
          if(c==0)return 0x9196D767012E33B2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Asignar estilista");
           if(c==0)return 0x70D6B1F10CE24AA9UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Asignar recepcionista");
         if(c==0)return 0x184448DE799AD0EAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Asignar florista");
          if(c==0)return 0xBF1949835F7EC500UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Asignar fabricante de rob\u00f3tica");
           if(c==0)return 0xEAD8DCC80FE18FD3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Asignar tarea");
          if(c==0)return 0xD098AA83AF2F32EEUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Atender cliente del sal\u00f3n");
        if(c==0)return 0x0577DC4EB7263659UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Asignar...");
         if(c==0)return 0x3823392DE4D4B9DAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Asignar {0}");
          if(c==0)return 0x316F600AF34D20F1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Asignar vendedor de limonada");
           if(c==0)return 0xC129ED6284D4D3A1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Atenci\u00f3n, tienda");
          if(c==0)return 0xF143664430AA11A4UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Asociaci\u00f3n de proveedores");
           if(c==0)return 0xE821B1E114602265UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Atletismo");
         if(c==0)return 0xF614FC5E2626F789UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Atender la cocina del restaurante");
          if(c==0)return 0xBD3EB90C15C56671UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Atender el podio del restaurante");
           if(c==0)return 0x6DB0B27F641A3A70UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Atuendo {0}");
          if(c==0)return 0x328944C4E19ACE1DUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Ayuda \u00fanica de \u00a720000.");
       if(c==0)return 0xC800FDABC4888BB0UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Ayuda econ\u00f3mica IV");
        if(c==0)return 0x726183324616179FUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Ayuda econ\u00f3mica I");
         if(c==0)return 0xC8D60F2C0BEDD8F5UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ayuda de capas del pelaje");
          if(c==0)return 0xEBAF5C04B2C6E281UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Autorizar o retirar acceso gratuito");
           if(c==0)return 0x561AEAEB87AD3298UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ayuda econ\u00f3mica III");
          if(c==0)return 0xC7776B1B8467A2E2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ayuda econ\u00f3mica II");
           if(c==0)return 0x726184324616193CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ayuda \u00fanica de \u00a71000.");
         if(c==0)return 0x0E7CD0BF1F1137CAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ayuda econ\u00f3mica del negocio");
          if(c==0)return 0xBE8A9BF6F1927021UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ayuda econ\u00f3mica V");
           if(c==0)return 0xC8D6102C0BEDDA12UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ayuda \u00fanica de \u00a710000.");
          if(c==0)return 0x0246F64146FC798BUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"A\u00f1adir capa");
        if(c==0)return 0x9B215013D7D4CDA9UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"A\u00f1adir");
         if(c==0)return 0xDDA8759D262FDD28UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ayuda \u00fanica de \u00a750000.");
          if(c==0)return 0x799EEEB2F5108BD5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ayuda \u00fanica de \u00a72500.");
           if(c==0)return 0xC406296190C81C44UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"A\u00f1adir a la cesta");
          if(c==0)return 0x1DDDAA35168A797BUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"A\u00f1adir puntos de extras de negocio");
         if(c==0)return 0x1D6892D79F0410BEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"A\u00f1adir mercanc\u00eda del inventario");
          if(c==0)return 0xBC6EFFA1C0D8CAE6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"A\u00f1adir la prenda seleccionada a la cesta");
           if(c==0)return 0xD7F493512AC0FE2EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"A\u00f1adir todas las insignias a este sim");
          if(c==0)return 0xBCB860A73EB9955BUL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Borla de maquillaje");
      if(c==0)return 0xA5A68608E4E73655UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Bazar floreciente");
       if(c==0)return 0x75A6D8A2FFFF08D9UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Bandeja del restaurante");
        if(c==0)return 0xF426EABE4A791F63UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Baked Alaska");
         if(c==0)return 0x65FED453F0B5CA7AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Bajar capa");
          if(c==0)return 0x41DA9A0550E81138UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"A\u00fan est\u00e1 explorando");
           if(c==0)return 0x6E5CB81C554483EEUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Bandeja Magisplay");
          if(c==0)return 0x1CB20C8290B10503UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Balance de sesi\u00f3n \u00b7 Beneficio acumulado: \u00a7{0}");
           if(c==0)return 0xF91A2E6A58E515CFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Barista");
         if(c==0)return 0xE43D81B2E8A50E7EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Barba y bigote");
          if(c==0)return 0xA2FA4A63A174402EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Barato");
           if(c==0)return 0x24E80A23342D2CA7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Barman");
          if(c==0)return 0x62E82905AB2D52B2UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Bien");
        if(c==0)return 0xD5174DD2037CCD41UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Beneficio acumulado: \u00a7{0}");
         if(c==0)return 0xBB2AEB045E3547A7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Beca Will Wright");
          if(c==0)return 0x005021DFE1F61ECFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ba\u00f1ador");
           if(c==0)return 0x443F1C0FEC120C8CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Besuqueo ardiente");
          if(c==0)return 0xC65321385461C9FDUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Besar...");
           if(c==0)return 0x35168D5AFE7CEBF7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Boleto original entregado por la m\u00e1quina.");
         if(c==0)return 0x325AC030AF47306AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Boleto Electr\u00f3n-Ticket");
          if(c==0)return 0x5EFF29E12D8D1C89UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Bobo");
           if(c==0)return 0x5CFAEA5185D8FC59UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Bolsa de compras");
          if(c==0)return 0xF499DE05D9E14892UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"CAS normal");
       if(c==0)return 0x5068F10748AAABBBUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Brindar");
        if(c==0)return 0x5AA9E1D3506BA210UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Borrar toldos \u00b7 arrastra o mant\u00e9n Ctrl");
         if(c==0)return 0xCAF0DF4A4D01E066UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Borrar capa seleccionada");
          if(c==0)return 0x14E3518530EC6E97UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Borra el otro estilo antes de sustituirlo.");
           if(c==0)return 0x320AAEDB719A6FABUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Boutique exclusiva");
          if(c==0)return 0x35778E2A780644B8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Borrar toldos \u00b7 arrastra un rect\u00e1ngulo");
           if(c==0)return 0xC716DE9DA96E97C3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Buscar marca");
         if(c==0)return 0x455692D10552D340UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Buscar comprador potencial");
          if(c==0)return 0x00C95C9C732B2632UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Bronce");
           if(c==0)return 0x686E97F3BAC31173UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Buscar objetivo");
          if(c==0)return 0xC918CD7C1BBBDB90UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Caja acumulada:");
        if(c==0)return 0x907B88E85FC776B2UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Cachorro");
         if(c==0)return 0xB059DD08D0844559UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cabeza para los n\u00fameros");
          if(c==0)return 0xE5EA85EDBC08760CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cabeza");
           if(c==0)return 0x1E33E22BDD6A597DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Caja");
          if(c==0)return 0x43B276DB359809C2UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cajero asignado. Atender\u00e1 esta caja durante su turno; conserva sus descansos programados.");
         if(c==0)return 0xE2428FC79CEF2A83UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Caja registradora \u00e2\u20ac\u201d Abren Negocios");
          if(c==0)return 0x4681BDBFB1F19720UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Caja registradora");
           if(c==0)return 0x43121C71469B8DC0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cajero de Abren Negocios");
          if(c==0)return 0xD5E3D62267263F22UL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
   else
   {
    c=string.CompareOrdinal(source,"Comprar ropa");
    if(c==0)return 0xE0866EE28D2A61A5UL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"Cerrar negocio");
     if(c==0)return 0x700EDA7B2FA9D57AUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Cambio de imagen");
      if(c==0)return 0x33A03F00CDE44848UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Cambiar mi pedido");
       if(c==0)return 0x6A029DB0284873BBUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Cambiar cuerpo");
        if(c==0)return 0x13CE4129C7ABB5CDUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Cambiar cara");
         if(c==0)return 0x1E33E22BDD6A597DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cambiar apariencia");
          if(c==0)return 0x4FCC5D4685A7E0B5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Camarero");
           if(c==0)return 0x4ADBA1F4284E9FE1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cambiar cola");
          if(c==0)return 0x401873BDBE8FEFFCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cambiar cejas / ojos");
           if(c==0)return 0xE6EF3ECF640CE551UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cambiar forma del pelaje");
         if(c==0)return 0xB12426C1D59F1DE0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cambiar estilo de vestir");
          if(c==0)return 0xD502341F57B45ECEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cambiar cuerpo y cara");
           if(c==0)return 0xD7FE5D19641CEA9CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cambiar hocico");
          if(c==0)return 0xF2574946E683AB49UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Cambiar raza para vender");
        if(c==0)return 0x9F3E677EBD614424UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Cambiar pedido para {0}");
         if(c==0)return 0x90743407DCCB449EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cambiar orejas");
          if(c==0)return 0xF5EDE29FA70665F9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cambiar nombre");
           if(c==0)return 0x629C7C07506AD3FBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cambiar raza en venta");
          if(c==0)return 0x9F3E677EBD614424UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cambiar precio");
           if(c==0)return 0xC030B4E69857ECEFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cambiar zona de maquillaje o vello corporal");
         if(c==0)return 0x78DDD91305C844E4UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cambiar salario");
          if(c==0)return 0xE11A7BA22006B47EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cambiar responsable");
           if(c==0)return 0x3BD0289DE4457EBAUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cambiarse de ropa...");
          if(c==0)return 0x779F12D44FD7EDC3UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Cari\u00f1oso");
       if(c==0)return 0x30629C7C4CB8D663UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Capa {0}");
        if(c==0)return 0x6878682B709FAFDBUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Cambio de responsable: {0}");
         if(c==0)return 0x62196B32C288AB0DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cambio de imagen \u00b7 \u00a7{0}");
          if(c==0)return 0x1DB8C1EE46E28712UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cambio de imagen gratuito");
           if(c==0)return 0x6DCA2243208E4167UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cancelar suscripci\u00c3\u00b3n de entrada");
          if(c==0)return 0x4157D6A3F46AA861UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cancelar");
           if(c==0)return 0x1D3EBB24A1BF4198UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cargando vista 3D...");
         if(c==0)return 0x35B55729E2BBE0F0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cara");
          if(c==0)return 0x1E33E22BDD6A597DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Capricornio");
           if(c==0)return 0x03834D01881141C8UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Carisma");
          if(c==0)return 0xA6CF8642C6CD9B5DUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Cejas y ojos");
        if(c==0)return 0xD4A7FEF143AC93ABUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Carta de {0}");
         if(c==0)return 0xEE67BF2A93C9C959UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Carta actual");
          if(c==0)return 0x65E153D8F041E95BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Caro");
           if(c==0)return 0x117F8543FF264734UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cejas");
          if(c==0)return 0x8D84B03165968F69UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Carta del restaurante");
           if(c==0)return 0xCB4A26A15037F957UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cerrado");
         if(c==0)return 0x54A1379090DE39EEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cereal");
          if(c==0)return 0xDF591EC56A476C24UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Centro de maquillaje \"Patito feo\"");
           if(c==0)return 0xB9319C65A8489E9EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cerrar Negocio");
          if(c==0)return 0x700EDA7B2FA9D57AUL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Color de pelaje y capa de marcas");
      if(c==0)return 0x92688769969BA5ECUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Cobrar compra");
       if(c==0)return 0xF5EF96415B273E8CUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Cierre al p\u00c3\u00bablico");
        if(c==0)return 0x39A23E4706865BA1UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Chef Salad");
         if(c==0)return 0xA8D8B4827A6E2E12UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cheesecake");
          if(c==0)return 0x3AD08F05B2206CC4UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Charla amorosa");
           if(c==0)return 0x0C248659C0B1551FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Chiringuito en bancarrota");
          if(c==0)return 0x5837FD3CE1193B53UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Chili Con Carne");
           if(c==0)return 0xB4F932FDE4C6B481UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cobarde");
         if(c==0)return 0x347D752E88F63646UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cliente");
          if(c==0)return 0x2008DB83C1BABE40UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cinco ayudas econ\u00f3micas \u00fanicas");
           if(c==0)return 0xAAB6A61E624BEC8EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cobrar a estos clientes");
          if(c==0)return 0x21861EBA5A405F5BUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Cocina requerida: {0}/10");
        if(c==0)return 0x42DB3FC57CDCD0B7UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Cocina");
         if(c==0)return 0x9A50DD23C832FE83UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cochino");
          if(c==0)return 0x4B171A810C6EE1A0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cobrar los cambios de imagen");
           if(c==0)return 0x96D92754320F1F27UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cocina de restaurante \u2014 Abren Negocios");
          if(c==0)return 0x1575DB19FA9A3B83UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cocina comercial original de Los Sims 2 Abren Negocios, con \u00e1rea de preparaci\u00f3n y fogones. Ocupa dos casillas de ancho. Asigna un cocinero y deja libre su frente para preparar y recoger los pedidos.");
           if(c==0)return 0x034C492AB5DBF98CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cola");
         if(c==0)return 0x401873BDBE8FEFFCUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Coger el dinero... dar el cambio... meter las compras en la bolsa... \u00a1Siguiente!");
          if(c==0)return 0xA431F5B143B0C9AEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cocina:");
           if(c==0)return 0xE831FD27D7A9C858UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Colas");
          if(c==0)return 0x9A2278040B3F5C1CUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Compra inmobiliaria nativa; requiere fondos");
       if(c==0)return 0x9E71B4C882C67D8AUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Comida: {0}");
        if(c==0)return 0xAEB6D4DB5FD21AC0UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Comer conmigo");
         if(c==0)return 0x060676A419F58541UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Colorete");
          if(c==0)return 0x82DA8DFDD38F1736UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Colores y marcas del pelaje");
           if(c==0)return 0x02A88E7B8123B898UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Comerciante en rodaje");
          if(c==0)return 0x58272F47A12989F1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Comer pedido del restaurante");
           if(c==0)return 0x1312A8A1BEBFE038UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Compra de mascota");
         if(c==0)return 0x429D676B135CCFAEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Compra abandonada");
          if(c==0)return 0x0D07BC2EE23AC0F8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Complementos del pelaje");
           if(c==0)return 0x30EAF18BAE7BDA07UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Compra en caja \u00b7 {0} productos");
          if(c==0)return 0x7EAF7AF5B9B2AA9EUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Comprar boleto de entrada");
        if(c==0)return 0x7DE12C590E4AA30EUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Comprador potencial: {0}\nInter\u00e9s de compra: {1}%");
         if(c==0)return 0x0627F1AC9541B24EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Compra primero el boleto de entrada en la m\u00e1quina Electr\u00f3n-Ticket. Despu\u00e9s puedes volver a iniciar la compra o pedir mesa.");
          if(c==0)return 0xDFCC89E06E095323UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Compra mayorista: {0}");
           if(c==0)return 0x88DE4BEED7C3987EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Comprar");
          if(c==0)return 0x4DFCD7463311FC37UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Comprar cambio de imagen de...");
         if(c==0)return 0x67670D56F2601DABUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Comprar cambio de imagen (\u00a7{0})");
          if(c==0)return 0x1DF96EDBFFF2E421UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Comprar boleto \u00c2\u00b7 \u00c2\u00a7{0}/h");
           if(c==0)return 0x788FBF6F56E5B1E4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Comprar coche expuesto");
          if(c==0)return 0xD8C0C52E118EDD45UL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"Coquetear...");
     if(c==0)return 0x20CDFBCC4B152C02UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Consultar cup\u00f3n");
      if(c==0)return 0xDCDB184A32E742D7UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Confirmar {0} contrataciones");
       if(c==0)return 0x66F0DD5BAE205C2AUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Comprar {0} por \u00a7{1}?");
        if(c==0)return 0xF713AF4793EAF795UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Comprar un local");
         if(c==0)return 0x6EF3842B70DD038CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Comprar ropa...");
          if(c==0)return 0x17C1DF7845F01624UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Comprar ropa para...");
           if(c==0)return 0x1D4F320CDD44E5BCUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Comprar una mascota");
          if(c==0)return 0x5CCC9BBE3AD65B4AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Comprar un local comunitario");
           if(c==0)return 0xCA218B0F74083403UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Conexiones");
         if(c==0)return 0x0A28B719C8F55EE6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Concedido por la rese\u00c3\u00b1a favorable de un cr\u00c3\u00adtico comercial cuya experiencia ha alcanzado al menos tres estrellas. Modelo de certificado nativo de Los Sims 3.");
          if(c==0)return 0x0E1B51EA94FC74FEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Compromiso por sorpresa");
           if(c==0)return 0xEDE05385ACC2E4F6UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Configuraci\u00f3n");
          if(c==0)return 0x5128466B7D53701CUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Considerar ropa sugerida");
        if(c==0)return 0xFF7E1F171376C212UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Conjuntos");
         if(c==0)return 0x4F91D9B23A1D75CDUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Conjunto completo");
          if(c==0)return 0x37C39D6750D2CE9CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Conjunto");
           if(c==0)return 0x4CC35991A08EE258UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Conserva su tarea y su salario pactado");
          if(c==0)return 0x2390C1D172B7DC43UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Conserva las compras pendientes. El personal puede recoger una bolsa abandonada sin cobrar al cliente.");
           if(c==0)return 0xB8194D28DBE15924UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Consulta con el gerente");
         if(c==0)return 0x5EE7A9FB5C92FB5DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Construyendo \u00b7 {0} \u00d7 {1}");
          if(c==0)return 0x5E66A513BD9A7D73UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Construir toldos \u00b7 arrastra un rect\u00e1ngulo");
           if(c==0)return 0xCF04779FE54E99D5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Consultar carta");
          if(c==0)return 0xE069E44D5DCF86ACUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Contratar Sim (dejar\u00e1 su empleo o profesi\u00f3n actual)");
       if(c==0)return 0xF70BAD5D56D2918DUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Continuar motivaci\u00f3n");
        if(c==0)return 0x8BE6D267921F6C78UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Consultar referencias del mod");
         if(c==0)return 0xCEE982F6E2702C66UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Consultar presupuesto y fidelidad");
          if(c==0)return 0xD58AE65C5618C3E8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Consultar negocio con el gerente");
           if(c==0)return 0xA936F77A39D79A15UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Continuar conexiones");
          if(c==0)return 0x6388A12F6C369DABUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Contemplar premio del negocio");
           if(c==0)return 0xFDDAF1226C1A0FD5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Contratar");
         if(c==0)return 0x76069FD85279BBB6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Continuar venta al por mayor");
          if(c==0)return 0x76B009320231B5A4UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Continuar percepci\u00f3n");
           if(c==0)return 0xF329475CA1EDC206UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Contratar Sim");
          if(c==0)return 0xCB0C2D928A286A4FUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Convocar empleados: {0}");
        if(c==0)return 0x47FC6D0108D2D38EUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Convencer");
         if(c==0)return 0xB69B7F20998509E1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Contratar empleados para este solar");
          if(c==0)return 0x4CC9B8144536A11CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Contratar empleado");
           if(c==0)return 0x83B4DAA38B12AA50UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Convocar empleados");
          if(c==0)return 0xD791C02C0F9875E6UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Coordinar a los empleados");
         if(c==0)return 0x8086B33FA433CF03UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Coordina el negocio, tambi\u00e9n con el hogar presente");
          if(c==0)return 0x9A8A2B3214BA8BC1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Coordina el negocio cuando el hogar est\u00e1 ausente");
           if(c==0)return 0x180B9FBC16194649UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Coquetear con...");
          if(c==0)return 0xB44CEB3E8020E4A0UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Dar propina");
      if(c==0)return 0xCA84C8D65F9184B7UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Cubo Stock-n-Stack");
       if(c==0)return 0x5E34A6EF3E7E1FDFUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Crear un perro");
        if(c==0)return 0x1E8764AC0FF399BCUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"CounterRevolution \u00b7 mostrador comercial");
         if(c==0)return 0x5A8636FE07D66DE0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cosmetolog\u00eda");
          if(c==0)return 0x183CCE448D8D37A1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Corretaje incipiente");
           if(c==0)return 0x3C26E056E0314DB8UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Crear un gato");
          if(c==0)return 0xE25DFBAEE16C4C09UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"CounterRevolution \u00b7 mostrador comercial \u00b7 esquina");
           if(c==0)return 0xE2798B72F439AE8FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Cualquier estilista disponible");
         if(c==0)return 0x5DB5C976CC0C9070UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Crepe Suzette");
          if(c==0)return 0x6C009CC2CA492CA5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Crear un uniforme");
           if(c==0)return 0x9110E88820CAA84CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cuando se trata de mentalizar a la gente, \u00a1nadie te gana! Ahora, cuando actives \"\u00a1Somos una pi\u00f1a!\" sobre ti mismo, despertar\u00e1s el entusiasmo de quienes te observen, sacrificando tus propias necesidades para aumentar las suyas. Utiliza esta poderosa habilidad con precauci\u00f3n.");
          if(c==0)return 0x776ACDE239ED4D00UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Cuerpo");
        if(c==0)return 0xF22FB80D2343A1D2UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Cuenta: ");
         if(c==0)return 0xAE954AEC6F214594UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cuenta de mesa: {0}");
          if(c==0)return 0xB55B5C9EF3A900B5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cuenta de mesa: ");
           if(c==0)return 0x1F76E4E05F29E201UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Cuentas \u00b7 Beneficio \u00a7{0} \u00b7 Stock \u00a7{1} \u00b7 Salarios \u00a7{2}");
          if(c==0)return 0x8BA1A6C22B99927BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cuenta: {0}");
           if(c==0)return 0x2121D162B1A997DDUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"C\u00e1ncer");
         if(c==0)return 0x563B4C6DEF1ED381UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Cup\u00f3n de comida gratuita");
          if(c==0)return 0x183C6D8311A72B90UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Cup O Ramen");
           if(c==0)return 0xCCCD1A4283152EE1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"DJ");
          if(c==0)return 0x6A398775045422F0UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Dejar que se vaya");
       if(c==0)return 0xEB1204F4D88784C2UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Degradar direcci\u00f3n");
        if(c==0)return 0x7B633AFE499EA75CUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Decra-Chill de Refrigifreeze");
         if(c==0)return 0x23D7C82707A1B67DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Dar y recibir propina");
          if(c==0)return 0xB08537681D597CF0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Dar un bocadito");
           if(c==0)return 0xEAA7BC05C94D83AAUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Degradar a empleado: {0}");
          if(c==0)return 0x403DB1DAEE01239BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Degradar a empleado");
           if(c==0)return 0xB1DEDBC768152E95UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Dejar de trabajar");
         if(c==0)return 0x0A25F18C4A890CA8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Dejar de encargarse del negocio");
          if(c==0)return 0x5AE9FBE8C3B76796UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Deja una casilla entre estilos diferentes.");
           if(c==0)return 0x4ED6DF86E357473CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Dejar pedido para el camarero");
          if(c==0)return 0xF239FFCF92889DCCUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Desactivar entrada de pago");
        if(c==0)return 0x55790CAD1D961C40UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Deportivo");
         if(c==0)return 0x1746EAD8B1A3933BUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Delineador");
          if(c==0)return 0x3D4BBDBB2AEC9BA4UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Delicado");
           if(c==0)return 0x4A77D9169A31AD88UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Desactivar cobro de entrada");
          if(c==0)return 0xEFEB592A3DCF0049UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Descanso");
         if(c==0)return 0x3C6E151AFC90FF9DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Descansando");
          if(c==0)return 0x2379DF8A34878765UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Desbloquea una venta muy persuasiva con coste de energ\u00eda y riesgo de perder fidelidad.");
           if(c==0)return 0xA2D06F914182CFF6UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Descuento al apreciado cliente");
          if(c==0)return 0x87FDEAD3DE02FA2FUL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
  }
  private static ulong Key1(string source)
  {
   int c;
   c=string.CompareOrdinal(source,"Fish - Golden Trout");
   if(c==0)return 0x97EE916481BF6C9AUL;
   if(c<0)
   {
    c=string.CompareOrdinal(source,"Especialista en rob\u00f3tica");
    if(c==0)return 0x5B2FA77790E2C949UL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"Elegir producto de reemplazo");
     if(c==0)return 0xE843CB033A70E61BUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"El cliente o el sill\u00f3n ya no est\u00e1n disponibles.");
      if(c==0)return 0x264F3A9834A4E97DUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Devoluci\u00c3\u00b3n de compra abandonada");
       if(c==0)return 0xA24AE569F6F567E8UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Despedir");
        if(c==0)return 0xB47B43B037008F8DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Deseo");
         if(c==0)return 0x30CEB712E8E1FED8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Descuento de proveedores al reponer objetos del cat\u00e1logo");
          if(c==0)return 0xD174929198BF83C3UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Descuento al por mayor");
           if(c==0)return 0xDBA7EEDD766771DBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Deslumbrar");
          if(c==0)return 0x339B438B337A458FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Deshacer toldos");
           if(c==0)return 0xF9D5AF050571A1FDUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Destreza manual");
         if(c==0)return 0x7CFDDD1B35D47E25UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Destreza");
          if(c==0)return 0x48CD2BDD0B29CE6BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Destacado punto de venta");
           if(c==0)return 0x96F1D42915E2A730UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Detener plataforma");
          if(c==0)return 0xE30D45632B9D535DUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Discurso motivacional");
        if(c==0)return 0xD89BB9A882C07DF9UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Dibuja el toldo en secciones de hasta 1.024 casillas.");
         if(c==0)return 0x30DC9681D150E216UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Diario");
          if(c==0)return 0xD81FF626D90BF478UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Devoluci\u00f3n de compra abandonada");
           if(c==0)return 0xA24AE569F6F567E8UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Direcci\u00f3n...");
          if(c==0)return 0x3587B4D929E50240UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Dinero");
           if(c==0)return 0x8976F59EEE1899B0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ejemplo cat\u00e1logo \u00a7100 \u00b7 Proveedor \u00a7{0} \u00b7 Venta \u00a7{1} \u00b7 Margen bruto \u00a7{2}");
         if(c==0)return 0xB5C9C1FF6BA30B03UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Disminuir precio");
          if(c==0)return 0xB21518562DD541CAUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Discurso motivador");
           if(c==0)return 0xD2284F254B203989UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"El Sim");
          if(c==0)return 0xF2F8DACB49194166UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"El solar ya no est\u00e1 en construcci\u00f3n.");
       if(c==0)return 0x9313046527A16B6DUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"El negocio cerr\u00c3\u00b3: falta alguien del hogar propietario o un gerente autorizado.");
        if(c==0)return 0x96680F04540E0F76UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"El cr\u00edtico ha publicado una rese\u00f1a favorable");
         if(c==0)return 0xEFE67FA3AB36B36CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"El cr\u00edtico ha publicado una rese\u00f1a desfavorable");
          if(c==0)return 0xB3823D639AF4114BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"El cr\u00edtico");
           if(c==0)return 0xA897DDF797EA0781UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"El letrero original de Abren Negocios. Abre o cierra el negocio al p\u00c3\u00bablico, convoca empleados y env\u00c3\u00ada al personal a casa. Todos los letreros del solar muestran el mismo estado: verde, abierto; rojo, cerrado. Col\u00c3\u00b3calo en una pared de una vivienda o local registrado como negocio.");
          if(c==0)return 0x383D8431BEC18E73UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"El juego rechaz\u00f3 el cobro.");
           if(c==0)return 0x8764104C7378DB3FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"El precio de esta selecci\u00f3n no es v\u00e1lido.");
         if(c==0)return 0x406551DB44D9C82CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"El negocio ya no existe.");
          if(c==0)return 0x6D85368A73A57795UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"El negocio ha cerrado.");
           if(c==0)return 0x50801B1CA03C8760UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"El premio \u00abLo mejor de lo mejor\u00bb est\u00e1 en tu inventario. Puedes colocarlo en la pared del negocio.");
          if(c==0)return 0xBA3CD2F0827248B5UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Electr\u00f3n-Ticket \u00b7 una hora");
        if(c==0)return 0x5492FB507E4BAE19UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Elecci\u00f3n del chef");
         if(c==0)return 0xA8126BAB224A4375UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"El toldo necesita una superficie nivelada en esta planta.");
          if(c==0)return 0xD0E63584E7BED0ADUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"El solar ya no existe.");
           if(c==0)return 0x18AE3BD3B3EB3C9AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Electr\u00f3n-Ticket");
          if(c==0)return 0xFB1C60E7A06C794AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Electr\u00c3\u00b3n-Ticket");
           if(c==0)return 0xE6CA791D8EA244AEUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Elegir plato");
         if(c==0)return 0x4D55934A64D2EFD8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Elegir otra");
          if(c==0)return 0x1476095D38D36ADCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Elegir cliente del sal\u00f3n");
           if(c==0)return 0xB1D366A7DBFF7811UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Elegir plato para el grupo");
          if(c==0)return 0x4A12FAE50EAD47F1UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Empresa en ciernes");
      if(c==0)return 0xCBA649D41DD5642DUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Elige tu mascota y ponle un nombre");
       if(c==0)return 0x69251DA5F4A031D8UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Elegir una raza");
        if(c==0)return 0x38D00813AB75FD64UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Elegir un color para el ojo derecho");
         if(c==0)return 0x37D39368F17F6629UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Elegir un atuendo del armario");
          if(c==0)return 0xA9E6462FB381AA4BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Elegir ropa");
           if(c==0)return 0x885724D236ADAF04UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Elegir un extra de negocio");
          if(c==0)return 0xB1A0C27559FFF4FCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Elegir un color para el ojo izquierdo");
           if(c==0)return 0x49C959BBDF6A16B7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Elige accesorios del pelaje");
         if(c==0)return 0xB4621DF9449341D9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Elegir y poner nombre a tu mascota");
          if(c==0)return 0x69251DA5F4A031D8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Elegir uniforme");
           if(c==0)return 0xACEE398131822211UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Elige el color b\u00e1sico del pelaje de tu mascota");
          if(c==0)return 0x9E9C580978F2D768UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Empleados contratados: {0}. Personal: {1}.");
        if(c==0)return 0xA98CABE5752ED1FAUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Eliminar el uniforme seleccionado; los uniformes asignados se conservan");
         if(c==0)return 0xBE9B7E5268D6D0EAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Eliminar capa");
          if(c==0)return 0x14E3518530EC6E97UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Elige un tipo de marcas");
           if(c==0)return 0x3C6F4AA0FA36981DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Empleados");
          if(c==0)return 0x284F5E708152C5FCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Empleado");
           if(c==0)return 0x254E6342BABC9807UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Empleo actual: {0}. Renuncia al confirmar la contrataci\u00f3n.");
         if(c==0)return 0x501F3EFF6988C357UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Empleo actual: {0}");
          if(c==0)return 0xF04269394F46DB27UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Empleados contratados: {0}. Personal: {1}/8.");
           if(c==0)return 0x47AD9E97A2FABC5CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Emporio con autoridad");
          if(c==0)return 0x3B3712056ACF6DA7UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Entretener...");
       if(c==0)return 0xC5080C67AC03C660UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Ense\u00f1ar una insignia");
        if(c==0)return 0x6134BBFB6E545736UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Encender letrero");
         if(c==0)return 0x15AEF748B1D2762EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"En este solar");
          if(c==0)return 0x3A73FD66AE982A49UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"En el solar");
           if(c==0)return 0xAEC6655A0AF67416UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ense\u00f1ar insignia");
          if(c==0)return 0x5C6277B2B8BF51C6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ense\u00f1anza pr\u00e1ctica \u00b7 +20 minutos de experiencia");
           if(c==0)return 0x78A43F519A425AD7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Entrada por hora");
         if(c==0)return 0xABB6B52FABE2F7AEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Entrada a {0}\nTarifa: \u00a7{1} por hora simulada, cobrada mientras permanezcas en el solar. Puedes finalizar la entrada desde este mismo men\u00fa.");
          if(c==0)return 0x14E4F92E16F40D55UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Entrada");
           if(c==0)return 0x9ED8271659F8F608UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Entrada por tiempo");
          if(c==0)return 0x0A7F6B396ABF8C9FUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Especialista en caja");
        if(c==0)return 0xC32F33A138D2EC03UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Eres el tibur\u00f3n de los tiburones. \u00a1Tu talento para cerrar los mejores tratos con mayoristas es legendario!");
         if(c==0)return 0x1BC49ED8CF0322E9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Enviar personal a casa");
          if(c==0)return 0xDB51E6F1273A4C8DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Enviar a casa el resto de la jornada");
           if(c==0)return 0xF63CF3D307B236D6UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Escorpio");
          if(c==0)return 0x3345DEEA12415686UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Especialista en preparaci\u00f3n de flores");
         if(c==0)return 0x04BA7862CD6F22EBUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Especialista en fabricaci\u00f3n de juguetes");
          if(c==0)return 0xD5A8F4AFC7605E42UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Especialista en estilismo");
           if(c==0)return 0xA279F1BC3523108BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Especialista en reposici\u00f3n");
          if(c==0)return 0x2E912393B2145685UL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"Est\u00e1 esperando el servicio en su mesa.");
     if(c==0)return 0x8053508E6BFABB03UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Establecimiento apreciado");
      if(c==0)return 0x83045140E2245CC9UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Esta opci\u00f3n est\u00e1 desactivada porque tu mascota no tiene el tipo de cola correcto.");
       if(c==0)return 0xC907B5D741A42272UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Espera a que termine el servicio para cambiar las tareas de este empleado.");
        if(c==0)return 0x6FFA38083F6D1E21UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Espejo de mano original del estilista.");
         if(c==0)return 0xC5A53353C77F27C4UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Espejo de mano de peluquer\u00eda");
          if(c==0)return 0x465865F885260DA2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Especialista en ventas");
           if(c==0)return 0x24BFC3E11085894BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Espera a que termine el guardado antes de retirar el mod.");
          if(c==0)return 0xDFBEE490A4692997UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Espera a que termine el cobro actual antes de cambiar el cajero.");
           if(c==0)return 0xB5DC09F0DAF652D9UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Esperar en la fila de caja");
         if(c==0)return 0xA0A8D05C0E75AA28UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Esperar ayuda sobre este producto");
          if(c==0)return 0x6F2CC38DE78041ADUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Esperando a ser atendido");
           if(c==0)return 0x99B8E677DBB41598UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Esperar en la mesa del restaurante");
          if(c==0)return 0x93B07D4CDC771534UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Establecer precio");
        if(c==0)return 0xF0815D28E1DBFD2BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Esta prenda ya pertenece al armario de tu unidad dom\u00e9stica.");
         if(c==0)return 0x99BE9FBEFDCC02B8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Esta prenda ya est\u00e1 en la cesta.");
          if(c==0)return 0xBCBED431D447FBB9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Esta prenda no es compatible con el armario de ropa.");
           if(c==0)return 0xD16BA589E96CE407UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Establecer negocio con entrada");
          if(c==0)return 0x32BCB763FD9BEC25UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Esta rama est\u00e1 completa o no tienes puntos disponibles.");
           if(c==0)return 0x6536C4C82F45D73BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Establecer restaurante en este solar");
         if(c==0)return 0xBE07EA72EB0AAB91UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Establecer precios de la carta");
          if(c==0)return 0xAA807508F491357FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Establecer precio del coche");
           if(c==0)return 0x7D8849ECFED8272CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Establecer tarifa por hora");
          if(c==0)return 0xA7DF0B14AE4B4458UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Este sill\u00f3n no ofrece un servicio de pago.");
       if(c==0)return 0x0D96A0AD593B7822UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Este Sim todav\u00eda no tiene insignias de talento.");
        if(c==0)return 0x6DA21A4FA9C07073UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Estado de \u00e1nimo: {0}/100");
         if(c==0)return 0x946F0F8C924B46C4UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Estado de \u00e1nimo: {0}");
          if(c==0)return 0xD8789ED237170C8CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Estado apagado del letrero.");
           if(c==0)return 0xBBA2A85ADFC26031UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Estante Just Shelves");
          if(c==0)return 0x3C7C1C6B8CD2028BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Estado y detalles");
           if(c==0)return 0x874EF4FD619CCE59UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Este cup\u00f3n permite comer gratis a tu Sim y a sus acompa\u00f1antes en un restaurante. \u00dasalo en el podio o con el recepcionista al pagar la cuenta.");
         if(c==0)return 0xDC269015A5959528UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Este cartel conserva el puesto del art\u00c3\u00adculo elegido por un cliente. Usa Reponer mercanc\u00c3\u00ada para llenar el mismo espacio. Se genera autom\u00c3\u00a1ticamente; no se compra por separado.");
          if(c==0)return 0xBD8011025DD975EFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Este art\u00edculo est\u00e1 a la venta. Ret\u00edralo de la venta para utilizarlo.");
           if(c==0)return 0xC3FF658286244F35UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Este mundo qued\u00f3 limpio de objetos y negocios del mod. Visita los dem\u00e1s mundos donde lo utilizaste y al terminar elige \u00abPreparar la partida\u00bb para retirar tambi\u00e9n su configuraci\u00f3n y colecci\u00f3n.");
          if(c==0)return 0xE0CB0B46D946B692UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Est\u00e1 atendiendo la recepci\u00f3n del restaurante.");
        if(c==0)return 0xBED5562B087F72BEUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Estrellas de fidelidad: {0}");
         if(c==0)return 0xBB9A37F04F100A99UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Estilo de toldo inv\u00e1lido.");
          if(c==0)return 0x80FC949D1BF738EEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Estilismo");
           if(c==0)return 0xB531D8CCE83C166FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Est\u00e1 atendiendo la caja. Espera a que termine su turno o est\u00e9 de descanso.");
          if(c==0)return 0x7DA25C549B278EFAUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Est\u00e1 cobrando una compra.");
         if(c==0)return 0x83ECC49D4A4F56D3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Est\u00e1 atendiendo una interacci\u00f3n del restaurante.");
          if(c==0)return 0x8176B596953ECF01UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Est\u00e1 atendiendo un pedido del restaurante.");
           if(c==0)return 0x904A972537BEA139UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Est\u00e1 decidiendo o esperando un cambio de imagen.");
          if(c==0)return 0x5C6ACCFDC23479DEUL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Expositor original de Abren Negocios. Coloca la mercanc\u00eda en sus ranuras y ponla a la venta.");
      if(c==0)return 0x6C87CDBA0FD192B3UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Evaluar inter\u00e9s");
       if(c==0)return 0x8FFAEEEE207F4AFDUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Est\u00e1 trabajando en la cocina del restaurante.");
        if(c==0)return 0xBD47EF0696868CA7UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Est\u00e1 pagando una compra.");
         if(c==0)return 0xBCEF1B87165A23BEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Est\u00e1 lleno: caben {0} art\u00edculos.");
          if(c==0)return 0xCDD604884DC2FDE1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Est\u00e1 esperando su turno para pagar.");
           if(c==0)return 0x4A2A12C225064DCDUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Est\u00e1 trabajando como estilista.");
          if(c==0)return 0x7EAF2A49330F3AC5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Est\u00e1 preparando o sirviendo una mesa del restaurante.");
           if(c==0)return 0x70CF039945E7C46FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Evaluar deseo");
         if(c==0)return 0x7C3116639B2AF2C5UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Evaluaci\u00f3n del cliente");
          if(c==0)return 0xB25A87244FB25ED3UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Est\u00e1s en la cola de cobro. Espera a que haya un cajero disponible.");
           if(c==0)return 0x624440ECFE85607AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Evaluar humor");
          if(c==0)return 0x69648F3D74874C07UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Examinar y comprar \u00b7 \u00a7{0}");
        if(c==0)return 0x88EA83D5C932277DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Examinar");
         if(c==0)return 0x5C2BC69FFB00B6F7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Evaluar...");
          if(c==0)return 0xC78D05EFEF33B7B6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Evaluar \u00e1nimo");
           if(c==0)return 0xED0FF8AA271DF2E7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Examinar servicio de cambio de imagen");
          if(c==0)return 0x364941AA46F1AF22UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Examinar mercanc\u00eda");
           if(c==0)return 0xDA89C175917CC412UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Expositor de mascotas \"Gato loco\"");
         if(c==0)return 0x7E4F1404E621A38EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Expandir / contraer");
          if(c==0)return 0xB13C6888F183453EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Existencias");
           if(c==0)return 0x9B8FEB4552F6ECACUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Expositor de mascotas \"Perrer\u00edas\"");
          if(c==0)return 0x529C20A8C2E0C18FUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Factura de restaurante enviada al hogar");
       if(c==0)return 0xC1FCDC5566647F66UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Fabricaci\u00f3n del negocio");
        if(c==0)return 0x96D5F17E2062C036UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Extras de negocio \u00b7 {0} puntos disponibles");
         if(c==0)return 0x98ABE16613C0100AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Extras de negocio");
          if(c==0)return 0x9CD21287811322AAUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Expositor original de Abren Negocios. Coloca la mercanc\u00eda en sus ranuras y ponla a la venta. Conserva el tiempo de frescura de los alimentos mientras permanezcan dentro.");
           if(c==0)return 0xADE32F03CE46C0F2UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Fabricaci\u00f3n de juguetes");
          if(c==0)return 0xFCA1732CD651706CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Fabricaci\u00f3n");
           if(c==0)return 0xED22C83FD26ACF53UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Fabricar para el negocio");
         if(c==0)return 0x68738ABCEC6B7CC3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Fabricante de robots");
          if(c==0)return 0x42ADDF2F648C40DBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Fabricante de juguetes");
           if(c==0)return 0x9A4AA19045FA6D83UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Facciones completas");
          if(c==0)return 0x084EE2651C72DB11UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Fijar precio del cambio de imagen...");
        if(c==0)return 0x2F9395EE48CF93B7UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Fidelidad del cliente");
         if(c==0)return 0xC362C83EF0407868UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Family Comfort Soup");
          if(c==0)return 0xBF8FB125849A9E8BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Falta el podio de recepci\u00f3n \u2014 Abren Negocios.");
           if(c==0)return 0xBE87F085C8649C41UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Fidelidad: {0} \u00b7 Compras: {1}");
          if(c==0)return 0x3A4A368C355F00EBUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Fish - Bass");
         if(c==0)return 0xE99E8BD0D07ECE1BUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Finalizar entrada de pago");
          if(c==0)return 0xE3D05146E83E52F1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Filet Mignon");
           if(c==0)return 0xD7BB09AC0B418E2AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Fish - Catfish");
          if(c==0)return 0x7BD24804FB58B0EDUL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
   else
   {
    c=string.CompareOrdinal(source,"Insignias de talento");
    if(c==0)return 0xCDB05CAC32BF3AA1UL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"G\u00e9minis");
     if(c==0)return 0xA6792F24F0A06A1AUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Fuera del solar");
      if(c==0)return 0x8DDF43BA2F4C0985UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Food Stand Mahi-Mahi");
       if(c==0)return 0xFF47E25D1ED13941UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Food Stand Charbroiled Catfish");
        if(c==0)return 0x706FCB94CCD380F4UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Florista");
         if(c==0)return 0xE78BB19F0CDE6553UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Flores");
          if(c==0)return 0x746428213A043362UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Fish - Rainbow Trout");
           if(c==0)return 0xBACE6949ED366A76UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Food Shrine \u00b7 congelador comercial");
          if(c==0)return 0xFC07C979D31A83F3UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Fondos insuficientes.");
           if(c==0)return 0x2412BBF977D1F6DFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Food Stand Flapjacks");
         if(c==0)return 0x5C38178900ADFBDAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Food Stand Chirashi");
          if(c==0)return 0x170B7A25BA6B75F4UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Food Stand Chicken Pot Pie");
           if(c==0)return 0x6A36B47DF7FDD15FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Food Stand Gyro");
          if(c==0)return 0xDB49020DA50AFDF1UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Forma del pelaje");
        if(c==0)return 0x9777BEF98D6B39E8UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Food Stand Rice Bowl");
         if(c==0)return 0xF6925B2551840207UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Food Stand Ramen");
          if(c==0)return 0x9E8419AE10890978UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Food Stand Pineapple Surprise");
           if(c==0)return 0x6EDDA2D5AD20D26DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Food Temple \u00b7 congelador comercial");
          if(c==0)return 0x5CE8BEC65D1C7385UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Food Stand Tropical Ribs");
           if(c==0)return 0x127511A38D8F7784UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Fried Chicken");
         if(c==0)return 0x3D1FD2C2F89C281AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Forzar Convertir en Gerente");
          if(c==0)return 0x08EA01E493D9CC69UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Formal");
           if(c==0)return 0x1DDCF51FBA634525UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Fuera de turno");
          if(c==0)return 0xE6209620989932B0UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Gestionar mercanc\u00eda");
       if(c==0)return 0x07B61D815C28EE0FUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Gato");
        if(c==0)return 0x7A5FE984F3060483UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Gan\u00f3 el premio \u00abLo mejor de lo mejor\u00bb");
         if(c==0)return 0x7DBE5EB9CDF102B8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ganancia: {0}");
          if(c==0)return 0x9B4D61469AC8230FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Gafas");
           if(c==0)return 0x28B5669C47046640UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Gatito");
          if(c==0)return 0xE1C87E008CCFB701UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Gastar broma a...");
           if(c==0)return 0x6D8CB2677E8B9048UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Genio");
         if(c==0)return 0xC0E2FCDB524BAAFEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Gelatin");
          if(c==0)return 0xC76C349B8ADB3D7CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"GazeEase Stow \u2019N\u2019 Show");
           if(c==0)return 0xBB69B1BEAB310621UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Gerente");
          if(c==0)return 0x42ED463ED377060FUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Grilled Cheese");
        if(c==0)return 0xC99FD506BF6D974AUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Gesti\u00f3n de gerentes \u00b7 {0}");
         if(c==0)return 0xDE46A74CC122C888UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Gesti\u00f3n de gerentes");
          if(c==0)return 0xCFBB8247444EE845UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Gesti\u00f3n autom\u00e1tica");
           if(c==0)return 0x545461613FB3C243UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Gran red de contactos");
          if(c==0)return 0x51D912893B6476A3UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Girar plataforma");
           if(c==0)return 0x8A253A504A2B668FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Guardarlas");
         if(c==0)return 0x35D627CAB2835D22UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Guardar este conjunto en la biblioteca del negocio");
          if(c==0)return 0x792018F9CC0C5272UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Guardado en tu armario");
           if(c==0)return 0x44FCF9137CCE4CF7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Guitarra");
          if(c==0)return 0x09966859BE12DBF5UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Hocico");
      if(c==0)return 0xF2574946E683AB49UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Hay demasiadas casillas de toldo en esta planta.");
       if(c==0)return 0xC5B8792374CD7136UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Hamburger");
        if(c==0)return 0xC35D6CF61EBE65DEUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Hablar...");
         if(c==0)return 0xD480FF7B53F05DCBUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Hablar con...");
          if(c==0)return 0x78DEEB58117A929DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Habilidades");
           if(c==0)return 0xDFA56596533926C4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Hacerme el trabajo de clase");
          if(c==0)return 0x6EAA2D1A6394CABBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Hacer \u00f1iqui \u00f1iqui");
           if(c==0)return 0xB7EABD39CF0B8151UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Has descubierto que algunos Sims desean en secreto poseer algo nuevo. \u00bfUn sill\u00f3n de cuero? \u00bfUn coche por control remoto? Tu Sim conoce la forma de interpretar las se\u00f1ales que delatan a los clientes, y utilizar \"Evaluar... Deseo\" para averiguar qu\u00e9 es lo que desean exactamente.");
         if(c==0)return 0x9182E3E7E6B2A808UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Has comprendido que los bienes y servicios no se venden sin una sonrisa. \u00bfMal humor? \u00a1No pasa nada! Has aprendido a pintarle una sonrisa en la cara a todo el mundo usando la interacci\u00f3n \"Hablar...Animar\".");
          if(c==0)return 0xD2097AC137E263F1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Has ampliado tu red con {0} contactos de {1}.");
           if(c==0)return 0x40C6D18E41AA451CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Has registrado {0}. Los servicios se reconocen por la mercanc\u00eda, el podio y las estaciones del solar. Asigna los puestos y abre al p\u00fablico.");
          if(c==0)return 0xF1C8C9F393B732FEUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Hembra");
        if(c==0)return 0x147D4C7A85BE2718UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Haz clic para elegir esta raza");
         if(c==0)return 0x1F933AA476FEB726UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Hay una interacci\u00f3n del mod que todav\u00eda no ha terminado. No se borraron sus registros; repite el comando cuando el Sim termine de salir de la animaci\u00f3n.");
          if(c==0)return 0xE57154E4EA12C6BAUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Hay referencias del mod en {0} mundos de viaje distintos. Vis\u00edtalos y elige \u00abPreparar este mundo\u00bb en el men\u00fa de desinstalaci\u00f3n. Despu\u00e9s vuelve y elige \u00abPreparar la partida\u00bb. \u00abRevisar estado\u00bb muestra los identificadores.");
           if(c==0)return 0xCC2CE77C90B2B8B7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"He fabricado m\u00e1s juguetes que Pap\u00e1 Noel... \u00a1Ahora esto es un juego para m\u00ed!");
          if(c==0)return 0xDFFA43C3847F209DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Haz clic para seleccionar y editar la capa de pelaje");
           if(c==0)return 0xEE707F69E4A0B8C3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Herramientas de construcci\u00f3n del negocio");
         if(c==0)return 0xAC63AE5383D8BFFAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Herramienta de maquillaje del estilista.");
          if(c==0)return 0x65616B83F21F2B6AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Herramienta animada del estilista.");
           if(c==0)return 0x63CF880ADC6F7E1AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Historial de caja");
          if(c==0)return 0x0B65587A91493F28UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Influencia");
       if(c==0)return 0x1F263A3250740BF0UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Hotdog");
        if(c==0)return 0xA7F311FE801C3F3DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Hora de apertura");
         if(c==0)return 0xB5DF06C0E04E5AAEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Hora de 0 a 23");
          if(c==0)return 0x3C1C78CBCD557EC1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Hocico y mand\u00edbula");
           if(c==0)return 0x551F7889A1D0F659UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Horario");
          if(c==0)return 0x1D7616141B689645UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Hora de cierre");
           if(c==0)return 0xEA598C7A7768F819UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Identifica al cliente con mayor probabilidad de comprar.");
         if(c==0)return 0xE2BFC885A58407C7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"H\u00edper");
          if(c==0)return 0x2940B3B647ECDCB6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Humor");
           if(c==0)return 0x3805D856528AA934UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Independiente");
          if(c==0)return 0x1D545285717053D7UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Informaci\u00f3n del negocio");
        if(c==0)return 0x435B497E8458FE3BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Influenciar para...");
         if(c==0)return 0x4A4A2802B7ADE24CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Influencia sencilla");
          if(c==0)return 0xA2687CD1BF0C108CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Influencia ilimitada");
           if(c==0)return 0x9F8618D5C6727694UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Informaci\u00f3n del empleado");
          if(c==0)return 0x04D488F1DCE36F2BUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Insignia de {0}: {1}.");
         if(c==0)return 0xB87919B5A1351EBCUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ingredientes: {0}");
          if(c==0)return 0xF7A9CBF39618A010UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Informe del gerente");
           if(c==0)return 0xDF5C2DC8AB19C7DEUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Insignias");
          if(c==0)return 0x44BFF3E8757A5D49UL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"Los nuevos clientes empiezan con +6 de relaci\u00f3n.");
     if(c==0)return 0x1C03587A88ADD044UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"La selecci\u00f3n supera las existencias o el presupuesto disponible.");
      if(c==0)return 0x576F71855BD4FE5CUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Jugar con...");
       if(c==0)return 0xF2DC087AED8900C1UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Invitar a comer");
        if(c==0)return 0x3C13522417E601C9UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Introduce un n\u00famero entero positivo que no supere {0}.");
         if(c==0)return 0xF0D08FDD7DAEA166UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Introduce el nombre de tu mascota");
          if(c==0)return 0x0E3EF3A002BDC6B2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Inter\u00e9s de compra");
           if(c==0)return 0xFB8B7B3304611710UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Invertir tanto esfuerzo en este negocio lo ha elevado a la m\u00e1xima categor\u00eda. Es hora de que mis ganancias se disparen...");
          if(c==0)return 0x7A3CBD08F7DBB734UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Introducir nombre");
           if(c==0)return 0x0E3EF3A002BDC6B2UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Irritar...");
         if(c==0)return 0xB7742BF1285DEBB0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ir a por un beb\u00e9");
          if(c==0)return 0x56EB8CCAB8A01850UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Invitar a la comida");
           if(c==0)return 0x0C5E258AEEC31674UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Irse sin pagar");
          if(c==0)return 0x6EA6D06B2E3B8EA8UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"La caja exclusiva para tus negocios. Col\u00c3\u00b3cala sobre una encimera, asigna un cajero o ati\u00c3\u00a9ndela con el propietario. Cobra la mercanc\u00c3\u00ada real de Abren Negocios; no vende productos predeterminados. Disponible para viviendas y locales comunitarios.");
        if(c==0)return 0x3888ADECF45D780DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Just Corner Shelves");
         if(c==0)return 0x06C855669EBC1B35UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Juguetes");
          if(c==0)return 0x3EAC0E3EF1281ACBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Jugar...");
           if(c==0)return 0x9040E996A901E7EEUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"La bater\u00eda del Servo. Se va descargando con el tiempo; cuando est\u00e1 muy baja, el Servo va a recargarse. Si se agota del todo, se apaga y alguien tiene que volver a encenderlo.");
          if(c==0)return 0x640302C740E524E5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Just More Corner Shelves");
           if(c==0)return 0x02776E3229961E3CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"La retirada no ha terminado: {0} No quites el paquete todav\u00eda. \u00abRevisar estado\u00bb muestra las referencias pendientes.");
         if(c==0)return 0x7BDCD6B122E0FBFAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"La red de contactos mejora m\u00e1s las relaciones y presenta m\u00e1s contactos.");
          if(c==0)return 0x197CCD56CF66DF2AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"La gente comienza a saber qui\u00e9n eres... \u00a1y les gusta lo que oyen! Ahora disfrutar\u00e1s de una ventaja inicial en todas tus nuevas relaciones.");
           if(c==0)return 0xFAB6E5BF6364B178UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"La selecci\u00f3n sale del solar.");
          if(c==0)return 0xE51E58F267F3321BUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Limpieza");
       if(c==0)return 0x6309CBA3675BEC34UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Letrero \"Abierto/Cerrado\" de Guerra y Comercio{0}");
        if(c==0)return 0x56D7205373E31151UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Layer Cake");
         if(c==0)return 0xC44D32B2F991E346UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Las ventajas personales no se duplican");
          if(c==0)return 0x9DFF7B006ECECD6BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Labios");
           if(c==0)return 0xAA378CB85117B3E8UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Letrero \"Abierto/Cerrado\" de Guerra y Comercio");
          if(c==0)return 0xF7E3BF91F7E54CD9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Leo");
           if(c==0)return 0x6193EE71DAF47BB5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Limpiar");
         if(c==0)return 0xA9F48837B8A50D16UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Lime Seared Prawns");
          if(c==0)return 0xB0D0C48320629704UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Libra");
           if(c==0)return 0xBBC97E5DA1A818AFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Limpiar la mesa");
          if(c==0)return 0x154C94C7BB44A94BUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Lo siento, pero en casa no nos queda sitio para otra mascota.");
        if(c==0)return 0xCDD8CB372A227C59UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Llevas {0} prendas \u00b7 \u00a7{1}. \u00bfQuieres elegir otra prenda?");
         if(c==0)return 0x370692436C7D735AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Llevar ropa informal");
          if(c==0)return 0x8946F67BE34AA2F2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Lista de acceso gratuito...");
           if(c==0)return 0x2575B5A9A296157BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Lo agradable que es el lugar donde est\u00e1 el Servo. Sube con una buena decoraci\u00f3n y baja con la suciedad.");
          if(c==0)return 0x937148B19F583296UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Los Sims 3\u2122 Abren Negocios");
         if(c==0)return 0x57C8A5257AFB8A27UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Logr\u00f3 llevar un negocio a la m\u00e1xima categor\u00eda");
          if(c==0)return 0xEA021BF21AA3F9A6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Lobster Thermador");
           if(c==0)return 0x36F15A9E3207B333UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Los nuevos clientes empiezan con +3 de relaci\u00f3n.");
          if(c==0)return 0xB26D5E3CE3037EB6UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Mercader del mont\u00f3n");
      if(c==0)return 0x4734DCE78C7FDBCBUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Manipular");
       if(c==0)return 0x4A40800CDA61B91AUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Macho");
        if(c==0)return 0x5C93CCCF91F67154UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"L\u00e1stima, no tienes suficiente dinero para comprar esta mascota.");
         if(c==0)return 0xFEFBD5ACA44933C1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Lunch Meat");
          if(c==0)return 0xFAF1A5047D667241UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Los toldos originales no admiten paredes diagonales.");
           if(c==0)return 0x13DE9143A02C1716UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Mac & Cheese");
          if(c==0)return 0x4CFED61E04BE4355UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"L\u00f3gica");
           if(c==0)return 0x9B85C03B2D080694UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Manipulaci\u00f3n");
         if(c==0)return 0xDA23EE4D5CED88D8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Mal pagado");
          if(c==0)return 0x894F6F531F9B36CBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mal");
           if(c==0)return 0x802484A4CA3011C1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Manipulaci\u00f3n descarada");
          if(c==0)return 0x81F4EECFDA5A8BDDUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Mejora la eficacia de las ventas sociales.");
        if(c==0)return 0x1BA50B099C6D22F3UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Masajista");
         if(c==0)return 0x83C2DF789D3F0C12UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Maquillaje de fantas\u00eda");
          if(c==0)return 0x6F930C2B7559DD47UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Maquillaje");
           if(c==0)return 0x04B8B1557D389314UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Materiales de cocina: {0}");
          if(c==0)return 0xFD182FC521DB96BDUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mascota completa");
           if(c==0)return 0x7AC8A64E8AD64D7BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Men\u00fa actual");
         if(c==0)return 0xEC5AA7CC05A04647UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Memoria num\u00e9rica");
          if(c==0)return 0xDFE2B6A27681208BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mejora la eficacia del \u00e1nimo laboral y desbloquea instruir empleados.");
           if(c==0)return 0x5A85E1AB361C023BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Men\u00fa del restaurante");
          if(c==0)return 0xE08504DD4BC7D0F9UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Mostrar este producto");
       if(c==0)return 0x3488230C214825BEUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Mirar ropa{0}");
        if(c==0)return 0xA9BE09E6D2B95E09UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Mi pedido");
         if(c==0)return 0x46F72E17D3CC618CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Mi negocio");
          if(c==0)return 0x51AE84A80E2B0250UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mercado mediocre");
           if(c==0)return 0x8954242D6BC41FD7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Mirar el escaparate");
          if(c==0)return 0xF7D7CBA5E335DCCCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mientras que la mayor\u00eda de la gente necesita un cargamento de amigos para ser realmente influyente, \u00a1a ti te basta con ser como eres! Con este extra, tu capacidad para influir recibir\u00e1 un empujoncito.");
           if(c==0)return 0x238D396F192087E0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Mostrador original de Abren Negocios. Admite la caja registradora y forma esquinas con los mostradores de su familia.");
         if(c==0)return 0x81B2C2E5D0487310UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Modo mayorista");
          if(c==0)return 0x0148471FCAEB38FFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Modificar la forma del pelaje");
           if(c==0)return 0x1CD219CC79866BEFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Mostrar aprecio...");
          if(c==0)return 0xB2EB73A4AA5A090AUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Mover capa abajo");
        if(c==0)return 0x41DA9A0550E81138UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Motivaci\u00f3n");
         if(c==0)return 0x6C7796ACBA7DBC88UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Mostrar un producto al cliente");
          if(c==0)return 0x02501F570E934D90UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mostrar objeto");
           if(c==0)return 0x9A2D82CF429C1941UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Mover al negocio; no se crea una copia");
          if(c==0)return 0xFC7C6FFC9A3C1AC1UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Muestra hambre, energ\u00eda y necesidades sociales del cliente.");
         if(c==0)return 0x1A3D3BE694EB85B9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Muestra el inter\u00e9s de compra y el producto examinado.");
          if(c==0)return 0xBDFA23CB04F06B32UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Mover capa arriba");
           if(c==0)return 0xCAD542578B41A613UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Muy barato");
          if(c==0)return 0xCFC451DB724DD216UL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
  }
  private static ulong Key2(string source)
  {
   int c;
   c=string.CompareOrdinal(source,"Precio actual: \u00a7{0}");
   if(c==0)return 0x58EA97DBA7100089UL;
   if(c<0)
   {
    c=string.CompareOrdinal(source,"Pancakes");
    if(c==0)return 0x294AC037C8CB0F65UL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"No se pudo recuperar una bolsa abandonada.");
     if(c==0)return 0xEA27B25F0977A278UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Nivel: {0}");
      if(c==0)return 0x93AFBE89F4C10AEBUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Necesitas un perchero con prendas y un probador libre en el mismo solar.");
       if(c==0)return 0xD0C7E7014CEC5786UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"M\u00e1scara de pesta\u00f1as");
        if(c==0)return 0x1B039720F044F4D8UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Muy mal");
         if(c==0)return 0xFFED2BA5C8F534F7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Muy caro");
          if(c==0)return 0x2699603866E860E2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Muy bien");
           if(c==0)return 0x255144B35894E730UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"M\u00e1quina original de Abren Negocios. Cobra una tarifa por hora a los visitantes que acepten la entrada. Permite activar y desactivar el cobro, ajustar precios y autorizar acceso gratuito.");
          if(c==0)return 0x77951038FBD7BDB0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Muy mal pagado");
           if(c==0)return 0x48B79A48E89A08E9UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Necesita un tel\u00e9fono disponible para consultar al gerente.");
         if(c==0)return 0xE81E581A3681D192UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Necesita cinco niveles de insignia en total. Oro cuenta como tres y plata como dos.");
          if(c==0)return 0x0AA24CD85327AC30UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"M\u00f3dulo original de Abren Negocios. Combina tramos, remates, esquinas, paneles y postes en Comprar/Construir; gira las piezas para adaptar el toldo a la fachada.");
           if(c==0)return 0x9ADACDCCC3ACDF24UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Necesitas Los Sims 3 \u00a1Vaya fauna! para usar este objeto.");
          if(c==0)return 0xF1D9A29CAD9A2496UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Negocio en preparaci\u00f3n");
        if(c==0)return 0x37C3C93C9D63234BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Negociador serio");
         if(c==0)return 0x327622E2943AC36FUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Nectarine Tartlette");
          if(c==0)return 0x20E9F3B3847605E8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Necesitas {0} estrellas de fidelidad para alcanzar el pr\u00f3ximo nivel.");
           if(c==0)return 0x1485E8AEAA53F32FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Negocio de {0}");
          if(c==0)return 0xC9075CBBA5EEE030UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Negocio comunitario mixto");
           if(c==0)return 0x9F71A398D49107D5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Nivel del negocio: {0}");
         if(c==0)return 0x4913F8DE049F715BUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ninguna");
          if(c==0)return 0xCAE2094B5EBE7CB9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Negocio{0}");
           if(c==0)return 0xB9F7186814AE8FBBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Nivel: 0");
          if(c==0)return 0xDFC7ECBA444B3A8BUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"No hay un estilista disponible para atenderte.");
       if(c==0)return 0x1F2FEA48E55A8ACCUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"No hay compradores potenciales presentes.");
        if(c==0)return 0xF29CF5B1F01E9C07UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"No hay cambios en esa selecci\u00f3n.");
         if(c==0)return 0x7A02877D5A026BFDUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"No hay cambios de toldos para deshacer.");
          if(c==0)return 0x303DA625F7D24E98UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No");
           if(c==0)return 0x75F3096A9A6B7D79UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"No hay candidatos disponibles.");
          if(c==0)return 0x2BAB79E36F6B052DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No hay candidatos disponibles");
           if(c==0)return 0x37DCED3B9794AD97UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"No hay mesas disponibles para este grupo.");
         if(c==0)return 0x256882CCCFA400A3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"No hay fondos suficientes para estas prendas.");
          if(c==0)return 0xD2D45BEDE80FBC51UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No hay fondos suficientes para comprar este local.");
           if(c==0)return 0x07C60F74585AA589UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"No hay sitio para otra mascota en casa.");
          if(c==0)return 0xCDD8CB372A227C59UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"No se pudo abrir el registro OFBDEBUG: {0}");
        if(c==0)return 0x87B88CAC5EC5395BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"No quedan existencias para a\u00f1adir m\u00e1s prendas.");
         if(c==0)return 0x6A8EF703CAE64AEEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"No hay una tarea disponible para esta orden.");
          if(c==0)return 0x155A828D6D6C7F1DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No hay un sill\u00f3n de peluquer\u00eda disponible.");
           if(c==0)return 0xCD8376B6DD8DD72EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"No se pudo abrir Construir/Comprar para el negocio.");
          if(c==0)return 0xB8A0C40E4237B028UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No se cre\u00f3 un archivo.");
           if(c==0)return 0xE33C8473F2960514UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"No se pudo completar el toldo. Diagn\u00f3stico guardado.");
         if(c==0)return 0x242E0051B245ED6AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"No se pudo completar el toldo.");
          if(c==0)return 0x149FF008AA604EECUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No se pudo atender al cliente. Comprueba que ambos Sims puedan acercarse y que el cliente siga considerando la oferta.");
           if(c==0)return 0xB20E2222F7D911A0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"No se pudo devolver una mercanc\u00eda pendiente a su puesto o inventario del propietario.");
          if(c==0)return 0x8EE8506D0B283B85UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Ofrecer cambio de imagen");
      if(c==0)return 0x0826D866A566959BUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"No tienes suficiente dinero para a\u00f1adir este art\u00edculo a la compra.");
       if(c==0)return 0x5140A4B0F02CA0C6UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"No se puede iniciar otra visita mientras haya una atenci\u00f3n pendiente.");
        if(c==0)return 0x880B68E408C4FE02UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"No se pudo verificar la cadena de posturas del Sim.");
         if(c==0)return 0x20D5E2F6809C6754UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"No se pudo situar el cursor dentro del solar. Diagn\u00f3stico guardado.");
          if(c==0)return 0xF29A6B3F2E2E2590UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No se pudo retirar un objeto del inventario: {0}");
           if(c==0)return 0x8374E2902677F4F0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"No se puede entrar en Construir/Comprar en este momento.{0}");
          if(c==0)return 0x72C0FD6100CB3C75UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No se puede a\u00f1adir la petici\u00f3n de cambio de imagen a la cola.");
           if(c==0)return 0x7189AFEBF18FEE29UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"No tienes fondos suficientes para a\u00f1adir esta prenda.");
         if(c==0)return 0x7B4263D19906A6E0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"No se puede vender este objeto mientras est\u00e9 ocupado o contenga otros objetos.");
          if(c==0)return 0x54E3FE2D9F657BE0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No se puede poner este objeto a la venta: debe estar libre y no contener otros objetos.");
           if(c==0)return 0xC7E3EC993216A244UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"No tienes fondos suficientes para este cambio de imagen.");
          if(c==0)return 0x7741FBB72F0B1EBBUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"OFBDEBUG activo. Registro persistente:\n{0}");
        if(c==0)return 0xD086017AC035CA4CUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Nombre del negocio");
         if(c==0)return 0xEE679B844CEB5A1CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Nombre");
          if(c==0)return 0xCD6EC3B2CB34362FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"No tienes suficiente dinero para comprar esta mascota.");
           if(c==0)return 0xFEFBD5ACA44933C1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Nuevo negocio");
          if(c==0)return 0xC926D0DFA47A2AB7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Normal");
           if(c==0)return 0xA1F4AD6E69B837CDUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Objeto fabricado real");
         if(c==0)return 0x1E6FD1BB91E3459FUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"OFBDEBUG: forzar gerente: {0}");
          if(c==0)return 0xF84843DD47260F46UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"OFBDEBUG desactivado. Registro conservado:\n{0}");
           if(c==0)return 0xB6DBE4533CB36EFCUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ofrecer aumento");
          if(c==0)return 0x2FD1135CF9D19709UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Oro");
       if(c==0)return 0x44FE8EA40FB12445UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Old Boys Club \u00b7 mostrador comercial \u00b7 esquina");
        if(c==0)return 0x66B0D865D92D26C6UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Ofrecer descuento");
         if(c==0)return 0x582C2B2045EB1BCDUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ofrecer cambios de imagen gratis");
          if(c==0)return 0x642D6CC688B643DEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ofrecer cambio de imagen gratuito a...");
           if(c==0)return 0x17BDF12A491E4D57UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Old Boys Club \u00b7 mostrador comercial");
          if(c==0)return 0xF60837B42274F9E5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ojos");
           if(c==0)return 0xE6EF3ECF640CE551UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ordenar");
         if(c==0)return 0xBEAD52A9CD89463AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Opacidad");
          if(c==0)return 0x836C34B799E0F593UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Omelette");
           if(c==0)return 0xAAC08904CFEC8373UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Orejas");
          if(c==0)return 0xF5EDE29FA70665F9UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Pagar cuenta del restaurante");
        if(c==0)return 0x945DF520EB304C3EUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Pagar compra");
         if(c==0)return 0xA0849B3B041D1BC7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Paga primero tu compra en la caja para poder hacer esto.");
          if(c==0)return 0x3BA31B22840D7364UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Paga entrada");
           if(c==0)return 0xA8308968B2D7A7B1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Pagar cuenta");
          if(c==0)return 0xF0A41333E2F8976CUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Pago justo");
         if(c==0)return 0x93C1C9EBBF494DAEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pagar por los art\u00edculos");
          if(c==0)return 0x09CA1CC711C31CFFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pagar factura {0} \u00a7");
           if(c==0)return 0xCC84A91E7A2BA117UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Pago por hora simulada dentro del local");
          if(c==0)return 0xE239BBF39CBBC85BUL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"Perchero de vestidos \u2014 Abren Negocios");
     if(c==0)return 0xA204A914B0F3817FUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Pedir para m\u00ed");
      if(c==0)return 0x33DBE30C2F87E42BUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Paso 3: Arquetipo y modificadores");
       if(c==0)return 0x31617792E8B0D200UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Parte inferior; pulsa otra vez para ver calzado");
        if(c==0)return 0x81E7D823945E656BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Para probar un conjunto, elige ropa de cuerpo entero o combina una parte superior y una inferior.");
         if(c==0)return 0x51043B5D3F848CEAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pantalla original de la m\u00e1quina.");
          if(c==0)return 0x4CA292C67996E5EFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pantalla Electr\u00f3n-Ticket");
           if(c==0)return 0x6F72ACAF607544AFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Parte inferior; pulsa de nuevo para ver el calzado de TS3");
          if(c==0)return 0x8DD9F019531D087BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Parte inferior");
           if(c==0)return 0xBE8FED20DEE8F176UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Paso 1: Elegir una raza");
         if(c==0)return 0x844ACBE6ADA9474BUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pasar tanto tiempo complaciendo a los clientes te ha proporcionado una memoria incre\u00edble. Ahora puedes llamar por tel\u00e9fono a cualquier ciudadano, \u00a1tanto si lo conoces como si no!");
          if(c==0)return 0x47B70F3353A0F7BFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Parte superior");
           if(c==0)return 0x713200ED66BE4A66UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Paso 2: Colores y marcas del pelaje");
          if(c==0)return 0x6C5B0C1E9719C6B9UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Pedir cambio de imagen gratuito");
        if(c==0)return 0x418B28213831E45CUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Pedir");
         if(c==0)return 0xA94B35F887320064UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pedestal Squat");
          if(c==0)return 0x6875A5FA4D389912UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Paso 4: Personalidad");
           if(c==0)return 0x759083C02E5A4151UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Pedir cambio de imagen");
          if(c==0)return 0xC3F7C69E70790D9EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pedir caf\u00e9");
           if(c==0)return 0x795790DF09E579F7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Pedir mesa para el grupo");
         if(c==0)return 0xFF4A10EEE3CBB68BUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pedir mesa");
          if(c==0)return 0xB3B613A468AA29A8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pedir cambio de imagen gratuito a...");
           if(c==0)return 0x8C606DFBFB7E56D0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Pedir m\u00e1s");
          if(c==0)return 0xC6EA30458F3F459AUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Pelaje suelto");
       if(c==0)return 0x646C94771774EF62UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Pelaje base");
        if(c==0)return 0x9642C677AF32C92DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Pedir sitio en la barra");
         if(c==0)return 0x2CBAD08A1B11525DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pedir para {0}");
          if(c==0)return 0x528AEB757C524726UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pedir para todos");
           if(c==0)return 0x72FBC606D9648427UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Peinados y sombreros");
          if(c==0)return 0x759F4C3B02E3553CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Peinado y color");
           if(c==0)return 0x779013C8159BAA9BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Pelaje rizado");
         if(c==0)return 0x3A8D75FAD1847D6FUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pelaje mullido");
          if(c==0)return 0xEDD408D98DB2550DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pelaje gre\u00f1udo");
           if(c==0)return 0x5E0B32B21587C778UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Pelaje suave");
          if(c==0)return 0xA3E3964D956B9756UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Perchero de ropa de lujo \u2014 Abren Negocios");
        if(c==0)return 0x038490D88351F1BBUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Peluquer\u00eda comunitaria");
         if(c==0)return 0xBE08261369A31921UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Peluquer\u00eda");
          if(c==0)return 0x18ACFD7B09E41567UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pelear con...");
           if(c==0)return 0x58DFB6A0089AE4CDUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Percepci\u00f3n");
          if(c==0)return 0x381D3892699299B0UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Perchero de vestidos de lujo \u2014 Abren Negocios");
         if(c==0)return 0xCB657F4BB2FA4E7AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Perchero de ropa \u2014 Abren Negocios");
          if(c==0)return 0xAC43CFB1F56551CDUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Perchero de ropa pr\u00e9mium \u2014 Abren Negocios");
           if(c==0)return 0xD04A90A701D5B645UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Perchero de vestidos pr\u00e9mium \u2014 Abren Negocios");
          if(c==0)return 0xC222E2BC5BCF2C51UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Planificar men\u00fa");
      if(c==0)return 0x69CF9709F5D75515UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Perro peque\u00f1o");
       if(c==0)return 0x7F54404F81F246D7UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Permite conocer contactos del cliente conversando.");
        if(c==0)return 0x8D468DB4555D6C59UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Perchero original de Los Sims 2. Exhibe quince unidades de ropa y permite probar, comprar o regalar prendas. El mobiliario permanece en la tienda al agotarse y puede reponerse.");
         if(c==0)return 0x9A0077AC50D7FCE2UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Perchero original de Los Sims 2. Exhibe diez unidades de ropa y permite probar, comprar o regalar prendas. El mobiliario permanece en la tienda al agotarse y puede reponerse.");
          if(c==0)return 0xD473EBF851FDEA73UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Perchero original de Los Sims 2. Exhibe diez unidades de ropa para comprar, regalar o probar. Mant\u00e9n libre el acceso a sus dos lados; al agotarse queda el perchero vac\u00edo y puede reponerse.");
           if(c==0)return 0x5721325B2F7CAB2DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Permite animar a un empleado.");
          if(c==0)return 0xD70393FB57AF4481UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Perezoso");
           if(c==0)return 0x9554627B69BE3906UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Perro");
         if(c==0)return 0x4A9A855DAE68BD2CUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Permite un discurso motivador para el equipo.");
          if(c==0)return 0xDA9F28B1CF8E141DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Permite consultar presupuesto y fidelidad del comprador.");
           if(c==0)return 0x942A07B048944D32UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Perro grande");
          if(c==0)return 0x85E1178017F0BD2DUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Pijama");
        if(c==0)return 0x1C1A262946BFC854UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Personalizar ojos de tu mascota");
         if(c==0)return 0x1A03B33434F078AFUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Personalidad convincente");
          if(c==0)return 0x6DA64CE3E225AFFCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Personalidad");
           if(c==0)return 0x1505B6ABABE2AF0FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Pie");
          if(c==0)return 0xD2E70ACAB933CEF7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Personalizar precio");
           if(c==0)return 0x5F285A4EBD18DC76UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Planificar atuendo...");
         if(c==0)return 0xDF8C7BD9D605CDE7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Piscis");
          if(c==0)return 0x334B639CA8DB99EEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Pintura");
           if(c==0)return 0x5347192E4F5F1961UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Planificar carta");
          if(c==0)return 0x08944D871509DFDAUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Poner coche a la venta");
       if(c==0)return 0xC28B9270CB80D930UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Podio de recepci\u00f3n \u2014 Abren Negocios");
        if(c==0)return 0x545B4044953B488BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Plataforma original de Abren Negocios. Coloca un autom\u00f3vil en su ranura, ponlo a la venta y fija su precio. El coche gira junto a la plataforma; la venta y reposici\u00f3n usan el sistema comercial del solar.");
         if(c==0)return 0x10FFF72799A4F441UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Plata");
          if(c==0)return 0x6E52F229DD4FA413UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Planificar uniforme de trabajo");
           if(c==0)return 0x661D4CB194FAF4F5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Podio de recepci\u00f3n original de Los Sims 2 Abren Negocios. Permite registrar un restaurante, organizar las mesas y administrar la carta. Asigna un recepcionista y deja libre el acceso al podio.");
          if(c==0)return 0xCB2369ABACE1E50AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Platos disponibles");
           if(c==0)return 0x19B06AC4E2A7EB0CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Poner a la venta");
         if(c==0)return 0x5A30523E0209855DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pole-Air \u00b7 congelador comercial");
          if(c==0)return 0xDCFBDAAA07D5B55BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Podio giratorio de concesionario");
           if(c==0)return 0xF6B339DD0536D38BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Poner a punto");
          if(c==0)return 0xDE78B7747D1DAB3CUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Pones el objeto del que no hay existencias aqu\u00ed, pones el objeto del que no hay existencias all\u00e1, y as\u00ed hasta reponerlo todo...");
        if(c==0)return 0x4D17B935E97D7477UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Poner objetos a la venta");
         if(c==0)return 0x52755EC1DB5C6E59UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Poner mercanc\u00eda a la venta");
          if(c==0)return 0x21D914CD6C0BB98EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Poner contenido a la venta");
           if(c==0)return 0x6C7A4D68FC8E837AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Poner objetos a la venta a:");
          if(c==0)return 0x93C5424E917596DBUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Precio");
         if(c==0)return 0xED95930ADD9B5723UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Pork Chop");
          if(c==0)return 0x28C1FBEE85B09CFFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Por cambio de imagen; el restaurante usa su propia carta");
           if(c==0)return 0xF3DC0F538AFD900CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Precio actual:");
          if(c==0)return 0xA438719B112C414BUL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
   else
   {
    c=string.CompareOrdinal(source,"Red social");
    if(c==0)return 0xEE06B1B2E825729AUL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"Probarse ropa...");
     if(c==0)return 0x5F48B9D9540D9C44UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Prenda adquirida");
      if(c==0)return 0x9017970DC008E422UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Precios de la carta");
       if(c==0)return 0x83D2B6CD4BEC1C68UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Precio por cambio de imagen");
        if(c==0)return 0x7F45363980EE9BE0UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Precio fijo en simoleones");
         if(c==0)return 0x13727C7A99EA3FADUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Precio del servicio");
          if(c==0)return 0x7602209BB1D2C7E2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Precio de nuevos productos");
           if(c==0)return 0x7C2BD5B192F57DD1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Precio personalizado:");
          if(c==0)return 0x3086E9CAC5BD8C96UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Precio personalizado");
           if(c==0)return 0x592D632103F4F225UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Precio: \u00a7{0}");
         if(c==0)return 0xF2D1243A3908AB89UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Precio por sill\u00f3n de peluquer\u00eda");
          if(c==0)return 0x1CEA39D90197D03CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Precio por servicio");
           if(c==0)return 0x608ACFC7682C1B9DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Precios");
          if(c==0)return 0x5E0F9F133E9D19C4UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Premio Lo mejor de lo mejor");
        if(c==0)return 0x967DDBE6904EF36FUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Preguntar...");
         if(c==0)return 0xAC529CBA5FFEB9F3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Predeterminado");
          if(c==0)return 0xEA4E9D0B556BF201UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Precios de mercanc\u00eda");
           if(c==0)return 0x56386D848FA57957UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Premio LeTourneau");
          if(c==0)return 0x205F74F5E722DE19UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Premio \"Primer simole\u00f3n\"");
           if(c==0)return 0x8786814B955ACC48UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Premio \u00abLo mejor de lo mejor\u00bb");
         if(c==0)return 0x0370CA6472555C9AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Premio de la C\u00e1mara de Comercio");
          if(c==0)return 0x8E8283EA08CAE16BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Premio de la Asociaci\u00f3n de Propietarios");
           if(c==0)return 0x0B6F51D057697E45UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Premio \u00c2\u00abLo mejor de lo mejor\u00c2\u00bb");
          if(c==0)return 0xF5362832F030BC69UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Preparar {0} para desinstalar Abren Negocios\n\nSe cerrar\u00e1n sus negocios, se devolver\u00e1n las compras sin pagar y se retirar\u00e1n {1} objetos del mod. Se conservar\u00e1n los atuendos guardados y los objetos nativos.\n\nAl terminar tendr\u00e1s que guardar en una ranura nueva, salir y quitar el paquete. Esta operaci\u00f3n no borra archivos ni otras partidas.");
       if(c==0)return 0xE4D17174F7C60712UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Preparar la bandeja de la mesa");
        if(c==0)return 0x1349AE92844B3149UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Preparar desinstalaci\u00f3n");
         if(c==0)return 0x27B824F2E5D16141UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Prendas elegidas");
          if(c==0)return 0xBAFB1BF41D9E5855UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Prendas de ropa");
           if(c==0)return 0x14C8147421044229UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Preparar este mundo");
          if(c==0)return 0x968AE37683C16A9DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Preparar desinstalaci\u00f3n de Open For Business");
           if(c==0)return 0xB3C7281106173A36UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Preparar pedido del restaurante");
         if(c==0)return 0xE76B3D3AE9B80EB3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Preparar la retirada completa del mod");
          if(c==0)return 0xDD71864CF3B0FB01UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Preparar la partida");
           if(c==0)return 0x6AAA2983FB65BD1BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Preparar retirada");
          if(c==0)return 0xCAAAE0E0B8D5442FUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Probador colonial \u2014 Abren Negocios");
        if(c==0)return 0xAA8DB8D753CEEB95UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Primero contrata un empleado desde el tel\u00e9fono o la computadora.");
         if(c==0)return 0x9F2F8F7F66FA4192UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Presentarse en la recepci\u00f3n");
          if(c==0)return 0x44B26B65D8F0D41DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Prescindir de empleado");
           if(c==0)return 0x0EBD19FD6D15A0F5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Probador colonial original de Los Sims 2 con cortinas animadas. Permite probar y cambiarse la ropa de la tienda. Mant\u00e9n libre su entrada para que un cliente pueda usarlo.");
          if(c==0)return 0xFE8C39FE37FEAA06UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Primero debe atender sus necesidades urgentes; despu\u00e9s volver\u00e1 a su tarea.");
           if(c==0)return 0x9516077625D7807CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Probador moderno \u2014 Abren Negocios");
         if(c==0)return 0xD7C82F5DEE9F9703UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Probador moderno original de Los Sims 2 con cortinas animadas. Mant\u00e9n libre su entrada para que tus clientes puedan probar la ropa.");
          if(c==0)return 0x316AE4E3F4093C44UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Probador de dise\u00f1o \u2014 Abren Negocios");
           if(c==0)return 0xD4EC95185C1FCA79UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Probarse ropa");
          if(c==0)return 0xAD3360CEF8F3B4F2UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Quitar asignaci\u00f3n");
      if(c==0)return 0xC1FB1678B09D8AEAUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Proveedores");
       if(c==0)return 0xB700A3C860D02F30UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Proveedor II");
        if(c==0)return 0xD24C33ADBD3677D3UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Propina para {0} (ingreso del empleado)");
         if(c==0)return 0x1FE1ED9137B977CBUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Propiedad del hogar");
          if(c==0)return 0x1EB90176640F39A0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Produce Market Shingle");
           if(c==0)return 0xBA0E20D77A6E66EBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Proveedor I");
          if(c==0)return 0x1104DE5EFB4FCFA5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Proponer...");
           if(c==0)return 0xE17131A30BD05F7AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Proveedor V");
         if(c==0)return 0x1104D75EFB4FC3D6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Proveedor IV");
          if(c==0)return 0xD24C34ADBD3679ABUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Proveedor III");
           if(c==0)return 0x83C50FB1C29F78F6UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Proveedor competente");
          if(c==0)return 0xD439EC7EEF09F1F5UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Queda una devoluci\u00f3n sin propietario o espacio disponible.");
        if(c==0)return 0x425FEBEC3B9CCE5EUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Puntos disponibles");
         if(c==0)return 0x58739A182AAF5DC9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Puntos de influencia insuficientes.");
          if(c==0)return 0xBBB9591252C5C441UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Proyecto comercial visionario");
           if(c==0)return 0xBA2BD425BB687E23UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"P\u00e1gina siguiente");
          if(c==0)return 0x1B967D2E415E7A1CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"P\u00e1gina anterior");
           if(c==0)return 0x223E327A1E736DC4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Quick Display de Sims Club");
         if(c==0)return 0x4217CFD982C95AB4UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Quejarse");
          if(c==0)return 0x85B20AC2227ED628UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Quedan referencias en otros mundos.");
           if(c==0)return 0x65340C6A3CB48CD7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Quitar");
          if(c==0)return 0x80FA73278DA07669UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Recoger compra abandonada");
       if(c==0)return 0xA73C951E7E68F82BUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Reaccionar al \u00f1iqui \u00f1iqui p\u00fablico");
        if(c==0)return 0x7BB8855FCC8BDA99UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Quitar la parte de apariencia de esta categor\u00eda");
         if(c==0)return 0x36C14D089B2322E1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Quitar de las nuevas contrataciones");
          if(c==0)return 0xADF554B3064547F2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Quitar de la venta");
           if(c==0)return 0xA8DE420009572A46UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Raza");
          if(c==0)return 0x146A7ACCA6B37EF6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Quitar la prenda de la cesta");
           if(c==0)return 0xBE870B1E66316A2CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Rechazar");
         if(c==0)return 0x9D24950B389ED374UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Recepci\u00f3n");
          if(c==0)return 0x91C511F0EA635875UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Realizar cambio de imagen");
           if(c==0)return 0xCED5C6E730DF8CC4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Recibir cambio de imagen");
          if(c==0)return 0x1D7818C2E4BC7615UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Recompensas por venta al por mayor");
        if(c==0)return 0x3BA3041D36DCC6F3UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Recompensas por motivaci\u00f3n");
         if(c==0)return 0x8FB2A4A1EEE0A8B4UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Recompensas por conexiones");
          if(c==0)return 0x138FF535AEC3B3FCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Recomendar comer aqu\u00ed");
           if(c==0)return 0x2D8368B441A444F5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Recompensas por percepci\u00f3n");
          if(c==0)return 0x04290508FE6C911AUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Red de contactos");
         if(c==0)return 0x867782665FD3A9B5UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Red");
          if(c==0)return 0x1F799EDBD89CBDB6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Recupera necesidades del equipo a costa de la energ\u00eda del propietario.");
           if(c==0)return 0x372EFB4A48E20144UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Red de poder");
          if(c==0)return 0x35E0D42DBF627E7AUL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"Rob\u00f3tica");
     if(c==0)return 0x9C2A0BCF5B9B7321UL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Reposici\u00f3n autom\u00e1tica");
      if(c==0)return 0x07BCA308CCD7920BUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Reponer mascotas");
       if(c==0)return 0x6D31F88E4E50E939UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Renunciar a asiento");
        if(c==0)return 0x7064E993E9287C5BUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Registrar negocio en este solar");
         if(c==0)return 0xF90AB28F866A38F9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Reduce el enfriamiento de las acciones de \u00e1nimo.");
          if(c==0)return 0xFB15B6723A21BBBBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Red supersocial");
           if(c==0)return 0x0A8436F7D42845B8UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Rehacer toldos");
          if(c==0)return 0x89B059900C60CDEDUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Registrar negocio en {0}");
           if(c==0)return 0xD85F47B03DE5F8F9UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Reponer art\u00edculos");
         if(c==0)return 0x27482F51C94B0E70UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Reponer");
          if(c==0)return 0xBF4EE3D1EB5CFD1BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Reparar");
           if(c==0)return 0xFD21863A89F5E40EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Reponer coche");
          if(c==0)return 0xA055A7C8A6C118B8UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Reposici\u00f3n al 12% de descuento.");
        if(c==0)return 0x4C6976C4661115D6UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Reponer {0} prendas por un total de \u00a7{1}?");
         if(c==0)return 0x3F3E679AA19C26D7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Reponer prendas");
          if(c==0)return 0x90CE1A0F873BB755UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Reponer por \u00a7{0}?");
           if(c==0)return 0xCED2DFD23D54CD3CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Reposici\u00f3n");
          if(c==0)return 0xEEB5922AE77212C2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Reposici\u00c3\u00b3n: {0}");
           if(c==0)return 0x8DA74EA38460D602UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Reposici\u00f3n al 24% de descuento.");
         if(c==0)return 0x65AA11F2A68CBED3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Reposici\u00f3n al 19% de descuento.");
          if(c==0)return 0xFB4F1482AE871B8AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Reposici\u00f3n al 15% de descuento.");
           if(c==0)return 0x670E196A58E47DA7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Reposici\u00f3n al 30% de descuento.");
          if(c==0)return 0x2F58DFC3D66CAF7EUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Retirar");
       if(c==0)return 0xAAAC98787E66B81AUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Responsable actual");
        if(c==0)return 0xF28453BE5774713AUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Reputaci\u00f3n notable");
         if(c==0)return 0x9C792C6CC4626DFAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Reputaci\u00f3n excelente");
          if(c==0)return 0x0884DA86E9806481UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Reposici\u00f3n de ropa \u00b7 {0} prendas");
           if(c==0)return 0xBF040AE17A6EF7DFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Requiere las habilidades y materiales nativos");
          if(c==0)return 0xD8AA8125E12B2291UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Reputaci\u00f3n, contactos y an\u00e1lisis de presupuesto");
           if(c==0)return 0xA81C661F2FA125C3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Restaurante de {0}");
         if(c==0)return 0x22C8C24B6C2A8107UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Restaurante comunitario");
          if(c==0)return 0x79043A6CC09C56F1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Responsable del negocio");
           if(c==0)return 0x7439696A1F2047ADUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Retirada completada. Guarda ahora con \u00abGuardar como\u00bb en una ranura nueva. Sal del juego normalmente y retira Elanvr_OpenForBusiness_TS3.package de Mods/Packages. Conserva la partida anterior como respaldo.");
          if(c==0)return 0x45FC5A8C8F6DA6CEUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Revisar o preparar la retirada del mod");
        if(c==0)return 0xCCDAA3F34F4751CBUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Revisar estado");
         if(c==0)return 0x4CD472E97FCE6E06UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Retirar objetos y negocios del mundo actual");
          if(c==0)return 0x7751061CDF075B17UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Retirar de la venta");
           if(c==0)return 0x8C0F2651A1FE1F66UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Revisar la carta del restaurante");
          if(c==0)return 0xCA3C7971C5B8588BUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Rid\u00edculamente caro");
         if(c==0)return 0x6ED0ED3738340B86UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Rid\u00edculamente barato");
          if(c==0)return 0x624677402DB66910UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ribs");
           if(c==0)return 0xD931CDAE95622FFFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Robar un bocadito");
          if(c==0)return 0x7C7393640AE2096EUL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Salmon");
      if(c==0)return 0x0A367C485C66EAC5UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Sagitario");
       if(c==0)return 0x03C1EF32205AB76BUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Ropa de exterior");
        if(c==0)return 0xC6A6D8BD9B8D325FUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Roedisplay \u00b7 esquina c\u00f3ncava");
         if(c==0)return 0x6BC42C0A56566221UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Roedisplay \u00b7 esquina convexa");
          if(c==0)return 0x3451C5DF16221476UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Roedisplay de Grant Industries");
           if(c==0)return 0x98AEA9E19866A392UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ropa de diario");
          if(c==0)return 0xDF47BA1A9844A424UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ropa adquirida");
           if(c==0)return 0x7D122130106DFA34UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ropa interior");
         if(c==0)return 0x5853CB3DB431BCA3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ropa formal");
          if(c==0)return 0x3CBFCDE12FFE55B4UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ropa deportiva");
           if(c==0)return 0xAB8D443A645E3FA7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"R\u00f3tulo comercial original de Los Sims 2. Se coloca en una pared exterior o interior y permite encender o apagar su iluminaci\u00f3n.");
          if(c==0)return 0xF88AFC1D9A938ECAUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Salario solicitado: \u00a7{0}/h");
        if(c==0)return 0xF80E5735793789F3UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Salario justo");
         if(c==0)return 0x9AD2EBDAFD059EA2UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Salario excesivo");
          if(c==0)return 0xA7B80E940991B270UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Salario absurdamente excesivo");
           if(c==0)return 0xD76821267F9E6386UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Salario por hora en simoleones");
          if(c==0)return 0x87CD8CC50DC0490AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Salario muy excesivo");
           if(c==0)return 0x6F3CF3FB76A2E879UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Salario: \u00a7{0}/h ({1})");
         if(c==0)return 0xC45F314243441DF2UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Salario: {0}");
          if(c==0)return 0xCA4F9D502519519EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Salario:");
           if(c==0)return 0x0505AD3B253C6D87UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Saldos a la deriva");
          if(c==0)return 0x28C247941BDD43D5UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Seleccionar opacidad de la capa actual:");
       if(c==0)return 0x836C34B799E0F593UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Seguir mirando");
        if(c==0)return 0xCCE39C4426211280UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Seguidor de la caja");
         if(c==0)return 0x9117BC63CE24BE34UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Se han a\u00f1adido {0} puntos de extras de negocio a \u00ab{1}\u00bb. Total disponible: {2}.");
          if(c==0)return 0x60CE8AEB99C8589FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Se devolver\u00e1 el importe de la compra.");
           if(c==0)return 0xCAB449FB2AC0EC61UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Seguir al recepcionista");
          if(c==0)return 0x059A191ABA34E81EUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Seguimiento del negocio");
           if(c==0)return 0xD976B644D793F561UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Seleccionar");
         if(c==0)return 0xB996C62FBA22E861UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Selecciona una prenda.");
          if(c==0)return 0x6BD2AEF426F973C5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Selecciona una prenda");
           if(c==0)return 0xB0BA509C47EBF981UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Seleccionar capa");
          if(c==0)return 0xFAC902DD833E37F0UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Sentarse en la mesa reservada");
        if(c==0)return 0x23D5F83FA208397EUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Seleccionar una raza");
         if(c==0)return 0x38D00813AB75FD64UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Seleccionar una forma de pelaje");
          if(c==0)return 0x880B50AD0A2B615DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Seleccionar prenda");
           if(c==0)return 0xE5ABAFA93CC7665CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Selecci\u00f3n: {0} prendas \u00b7 \u00a7{1}. \u00bfElegir otra prenda?");
          if(c==0)return 0x0F94807DD10930CCUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ser chef");
         if(c==0)return 0xAAE424B3D0D42819UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ser camarero");
          if(c==0)return 0x78FCF5FE26879BE5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ser cajero");
           if(c==0)return 0xFDEA78501A78B374UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ser encargado de comedor");
          if(c==0)return 0xA72B27066D91AAEEUL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
  }
  private static ulong Key3(string source)
  {
   int c;
   c=string.CompareOrdinal(source,"Trabajar de recepcionista");
   if(c==0)return 0x44208AEDE858255BUL;
   if(c<0)
   {
    c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 Pole");
    if(c==0)return 0xEF84643DF1B98982UL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"Te has dado cuenta de que venderle algo a un gru\u00f1\u00f3n que odia tu tienda puede resultar complicado. Ahora, si activas \"Buscar objetivo\" sobre ti mismo, \u00a1detectar\u00e1s qui\u00e9n es el mejor candidato para comprarte algo!");
     if(c==0)return 0xD5F55935248D18BBUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Sin insignias");
      if(c==0)return 0xFF9E06425EF183F8UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Sim no disponible");
       if(c==0)return 0x7B0CDA33C8617696UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Servir pedido del restaurante");
        if(c==0)return 0x231E5E9C01C91CD4UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Servir comida");
         if(c==0)return 0xF64CDAA227913F52UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ser personal de caja");
          if(c==0)return 0x8B2BB1CA2CB1CD36UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ser estilista");
           if(c==0)return 0x981087D6F3898ADFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Servir la mesa");
          if(c==0)return 0xC11CFF1FFC090973UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Servir la comida de la mesa");
           if(c==0)return 0xA86C0D38DF69BF3EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Si le ofreces un aumento, cobrar\u00e1 \u00a7{0}/h.");
         if(c==0)return 0x2F5EFC7541980A5EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Sesi\u00f3n actual");
          if(c==0)return 0x42B690BBCDC7F98BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Servir pedido en la mesa");
           if(c==0)return 0x1EE9A3DA95E3153DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Si quieres a\u00f1adirle marcas a tu mascota, simplemente a\u00f1ade una nueva capa. Haz clic en el bot\u00f3n \"A\u00f1adir capa\" y selecciona la marca deseada y un color. \u00a1Utiliza este proceso para a\u00f1adir tantas capas como quieras hasta crear la mascota perfecta!");
          if(c==0)return 0xEBAF5C04B2C6E281UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Sin ajuste");
        if(c==0)return 0x547038B1159DF221UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Sims disponibles para contratar");
         if(c==0)return 0x225ED8C8FA8A761EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Simplemente influyente");
          if(c==0)return 0xF9FAEFF7FA9121B9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"SimCity SynapseSnapper");
           if(c==0)return 0x79FE9CA6422347B6UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Sims restantes que puedes contratar: {0}");
          if(c==0)return 0xB23A0478685FDBC6UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Sims restantes que puedes contratar: 8");
           if(c==0)return 0x58CA57B6D48A011EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Sin empleo");
         if(c==0)return 0x6151369ECF6A6708UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Sin asignar");
          if(c==0)return 0xF219FFA7E3ECDBF7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Sin asignaci\u00f3n exclusiva");
           if(c==0)return 0xD27F5E0342432A2DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Sin insignia");
          if(c==0)return 0xF3B457C6E5F86ADFUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Spaghetti");
       if(c==0)return 0x27C97CBC8BEE80F2UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Solar: {0}\n{1} \u00b7 {2}\nRango: {3} \u00b7 Fidelidad: {4} estrellas\nBeneficio acumulado: \u00a7{5}\nEmpleados: {6}");
        if(c==0)return 0xD0BB7A922C7CF902UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Sin tarea");
         if(c==0)return 0x1448CC5233FA99D3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Sin negocio");
          if(c==0)return 0x0B52B6D752273EBCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Sin insignias de talento.");
           if(c==0)return 0x857810FDA71093B1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Solar no disponible");
          if(c==0)return 0x54B8FEC8F2984C7DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Smartphone{0}");
           if(c==0)return 0xE766E8A483DC6C5DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Sombra de ojos");
         if(c==0)return 0x0B3DAF3F44856D4FUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Solo se puede ascender a gerente en un negocio de un solar comunitario.");
          if(c==0)return 0xB0F7061150389C49UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Solo agua");
           if(c==0)return 0xE14011147DFF3D83UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Soplar beso");
          if(c==0)return 0xADEB0ADF9BBD18CBUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Tanto estornudar y pincharse con las espinas no fue en vano... \u00a1Ahora domino este campo!");
        if(c==0)return 0x19F8E1DCF8193CF6UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Sugerir ropa para...");
         if(c==0)return 0xDF97C805A7405BB6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Sugerir ropa");
          if(c==0)return 0x4BC35533A164C576UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Subir capa");
           if(c==0)return 0xCAD542578B41A613UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"S\u00ed");
          if(c==0)return 0xBACC57C087DA7F8DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Sugerir un atuendo");
           if(c==0)return 0x49B27162DA00667EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Tarifa por hora simulada. Las suscripciones existentes conservan su tarifa aceptada.");
         if(c==0)return 0x1341822A9C3E624DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Tarea principal");
          if(c==0)return 0xB498FFD4FD41C3A0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Tarea actual: {0}");
           if(c==0)return 0x35CD455B0BDA9A82UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Tauro");
          if(c==0)return 0x2BB819F227FA18B5UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Toldo \"Lo que nadie cont\u00f3, cap\u00edtulo III\" de Singermornings");
      if(c==0)return 0x11FCA2B9DA128935UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Tienducha pachucha");
       if(c==0)return 0xD6FC853E9D4D6725UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Terminar de probarse ropa");
        if(c==0)return 0x5378AF381A21D4A2UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Termina tu visita al restaurante para poder hacer esto.");
         if(c==0)return 0x641691C182BF7C0EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Termina tu servicio de estilismo para poder hacer esto.");
          if(c==0)return 0xAAA18A85E30B8603UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Termina primero la compra o el servicio pendiente.");
           if(c==0)return 0xFE8CDDF5933123A1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Terminar de pedir");
          if(c==0)return 0x8CF0FF0BBE5B5034UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Termina y paga la compra o el servicio pendiente antes de pedir mesa.");
           if(c==0)return 0x6A7F683F7B6777CCUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Tienda comunitaria de ropa");
         if(c==0)return 0xE70812E566CE2C32UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Tienda");
          if(c==0)return 0x25A4B1449C078659UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Tibur\u00f3n de tiburones");
           if(c==0)return 0x37EAA3FA072765A4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Tienda y restaurante comunitarios");
          if(c==0)return 0x956C82E73C71F147UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Toldo \"Capricho\" en blanco");
        if(c==0)return 0xD397023B838B4A45UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toaster Pastry");
         if(c==0)return 0x30CBADF89E93CBC6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Tijeras de peluquer\u00eda");
          if(c==0)return 0xD3487F7E214D9EF0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Tienes una idea bastante aproximada del aspecto que tiene un cliente feliz. Ahora podr\u00e1s utilizar \"Evaluar.../Humor\" para evaluar lo contento o malhumorado que est\u00e1 otro Sim, \u00a1lo que te convertir\u00e1 a ti en un Sim feliz!");
           if(c==0)return 0xE02DC06CF9E92B7AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo \"Capricho\" en amarillo");
          if(c==0)return 0x6C764EBC1E7B005AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Todav\u00eda quedan objetos o acciones del mod. No retires el paquete.");
           if(c==0)return 0x2A94729F29773504UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo \"Lo que nadie cont\u00f3, cap\u00edtulo I\" de Singermornings");
         if(c==0)return 0xDE7513194D2E9E0BUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo \"Capricho\" en rosa");
          if(c==0)return 0x388A30B708DB42CEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo \"Capricho\" en p\u00farpura");
           if(c==0)return 0xE9127EDF4E6B5E80UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo \"Lo que nadie cont\u00f3, cap\u00edtulo II\" de Singermornings");
          if(c==0)return 0x65B3E3CD5C76B502UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 HCap");
       if(c==0)return 0x46621C576FD4F43CUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 HExt");
        if(c==0)return 0x162EEBE62F5951E3UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo borrado");
         if(c==0)return 0x0360E18AF7A95BD0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo \"Vaya por la sombra\"");
          if(c==0)return 0xB806C96B9B4594C7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo \"Lo que nadie cont\u00f3, cap\u00edtulo IV\" de Singermornings");
           if(c==0)return 0x1133C5088F47915CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 HCorner");
          if(c==0)return 0x6D2DF6D010358DABUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 HCap");
           if(c==0)return 0xCF2AC34634461B70UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 QExt");
         if(c==0)return 0x24F1E5C4FB06CE46UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 QCap");
          if(c==0)return 0xAF64CD2E36E0B25AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 Pole");
           if(c==0)return 0x8496DAEE08DE5216UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 Intl \u00b7 Tile");
          if(c==0)return 0x4D09E84EDEC60FA4UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 QExt");
        if(c==0)return 0xD504F2810F1522ABUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 Pole");
         if(c==0)return 0xC29F105792889586UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 HExt");
          if(c==0)return 0x6C8FF4582563DA87UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 HCorner");
           if(c==0)return 0x3EE9B4CD6F645306UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 QCap");
          if(c==0)return 0x1708FA04F125E20CUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 HCorner");
         if(c==0)return 0x997980A3175F0ED1UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 HCap");
          if(c==0)return 0xCCB37219711CDF74UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBlueStripes \u00b7 Tile");
           if(c==0)return 0xA24904638DC494C4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 HExt");
          if(c==0)return 0xD75921F4406D7D3BUL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 QExt");
     if(c==0)return 0x391FBBA2219F3C3DUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 QCap");
      if(c==0)return 0xD18E2A50259D3944UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 HCap");
       if(c==0)return 0xB9A88780D4091D1AUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 HExt");
        if(c==0)return 0x7B062F9A8439D9DCUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 Tile");
         if(c==0)return 0x127E6C81DD9BD1D6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 QExt");
          if(c==0)return 0x5C6C82E0F4A98504UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundBrassBlue \u00b7 QCap");
           if(c==0)return 0x373E568563BAD99DUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 HCorner");
          if(c==0)return 0x9D826F573518D2DDUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 HCap");
           if(c==0)return 0x8F3B511911336372UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 QExt");
         if(c==0)return 0xA48C487A179C15E6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 QCap");
          if(c==0)return 0x0A1E0E1D5CAFB8C2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 Pole");
           if(c==0)return 0x31AE23BCD3958213UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundCreamGreen \u00b7 Tile");
          if(c==0)return 0xA86A72CA5B646BD8UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 Tile");
        if(c==0)return 0x183A9A0DF87FE73DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 Pole");
         if(c==0)return 0xAA8E39A8328B238AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 HExt");
          if(c==0)return 0xF218BC46B6005332UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 HCorner");
           if(c==0)return 0x0B74EED01D91B735UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 QExt");
          if(c==0)return 0x7E535DABF8FD199DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 RoundGreenStripes \u00b7 QCap");
           if(c==0)return 0x13B6632CD1791247UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 HExt");
         if(c==0)return 0x3D67729C4C4E8CFDUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 HCorner");
          if(c==0)return 0x5A7DA6D12740BB78UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 HCap");
           if(c==0)return 0xB589A579851F9DB3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 Pole");
          if(c==0)return 0x6003FE1B2D254435UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 HCorner");
       if(c==0)return 0xA8EE31AC2E1699CDUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 Pole");
        if(c==0)return 0x1FA9476748656737UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 HCap");
         if(c==0)return 0xECCE6F71502357B5UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 Tile");
          if(c==0)return 0x2AC1BBC4F615B662UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlue \u00b7 QExt");
           if(c==0)return 0x40F4E0B1993C6300UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 HExt");
          if(c==0)return 0x4EB3F9F9E1B524EBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 HCorner");
           if(c==0)return 0xB822CE2435F541D7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 Tile");
         if(c==0)return 0x0990059422DDA753UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 QExt");
          if(c==0)return 0x7F7D169DC8452C6FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantBlueStripes \u00b7 QCap");
           if(c==0)return 0x4BD2DFD0306D7535UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 HCap");
          if(c==0)return 0xDE3FD62433BA818FUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 HCap");
        if(c==0)return 0x68E7351B9C894147UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 QCap");
         if(c==0)return 0x60B75A3E11DFB117UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 Pole");
          if(c==0)return 0x927E53362F29D8CFUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 HExt");
           if(c==0)return 0xE447975416346CBFUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 Tile");
          if(c==0)return 0x5C49AE273E871979UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRed \u00b7 QExt");
           if(c==0)return 0x161C1A94B4D89E8BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 Pole");
         if(c==0)return 0xBD812F0B34796D62UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 HExt");
          if(c==0)return 0x27780CC9DDA280A0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 HCorner");
           if(c==0)return 0x14A7E7533366F60BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 QCap");
          if(c==0)return 0xF8F652B5D5E0D5FCUL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 Tile");
      if(c==0)return 0x83A73BECCF40340FUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 HExt");
       if(c==0)return 0xF5A0ED1A67136525UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 QCap");
        if(c==0)return 0x6E11AAEF8F06ADA9UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 HCorner");
         if(c==0)return 0xCD3BE0FFEF933349UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 HCap");
          if(c==0)return 0x8C26894307491453UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 SlantRedStripes \u00b7 Tile");
           if(c==0)return 0x34B6E5C5BE81E5A5UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 Pole");
          if(c==0)return 0xC653A4D3E32016E8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 HExt");
           if(c==0)return 0x5A1C59585EA720D3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 HCap");
         if(c==0)return 0x87743FA1EE0C676FUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 Tile");
          if(c==0)return 0x3AADB8CFEC971C27UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookMidas \u00b7 QExt");
           if(c==0)return 0x2B2F7CFB5BE0C37EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 HCorner");
          if(c==0)return 0xF2F89104F014A683UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 HCorner");
        if(c==0)return 0x7CA8496F2E48CE79UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 QExt");
         if(c==0)return 0x36734FFE2DC70CF7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 QCap");
          if(c==0)return 0x2BA34115A3CE6468UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 Pole");
           if(c==0)return 0xF021493D4B8762E0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 HCap");
          if(c==0)return 0x945FD28D2688F1E5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookPurple \u00b7 Tile");
           if(c==0)return 0x56717C6D80ED296EUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 QCap");
         if(c==0)return 0xDC9F0DC5D62CE106UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 Pole");
          if(c==0)return 0xDB24CA554D3AF1D0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 HExt");
           if(c==0)return 0x2BB0447043524EC9UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookRose \u00b7 QExt");
          if(c==0)return 0xEE0355FDB6812AC9UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Toldo liso \"Bueno, bonito y sombreado\", segunda versi\u00f3n");
       if(c==0)return 0x23149018093342E6UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 QExt");
        if(c==0)return 0x4491233E776CC460UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 HExt");
         if(c==0)return 0x0B0083D12B51A5FAUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 HCorner");
          if(c==0)return 0xA62E39A7E9D1E929UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 HCap");
           if(c==0)return 0xEBEC0ECACF6B81C4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 QCap");
          if(c==0)return 0xAFEC501FB29A36F0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 Pole");
           if(c==0)return 0x9AE932BB238C8D32UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Toldo deshecho.");
         if(c==0)return 0x2E25D3FD3EF53217UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo construido");
          if(c==0)return 0x2D13A55FCF227119UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo comercial \u00b7 StoryBookWhite \u00b7 Tile");
           if(c==0)return 0x665A3B0D716EC2C0UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldo liso \"Bueno, bonito y sombreado\"");
          if(c==0)return 0xEE5BFB6F4639D9CEUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Toldos \u00b7 selecciona un estilo y arrastra");
        if(c==0)return 0xED3811F87ACA9ED4UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Toldo rehecho.");
         if(c==0)return 0x6B455ABC977DAC09UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Toldo rayado \"Bueno, bonito y sombreado\", segunda versi\u00f3n");
          if(c==0)return 0x970490B5C714F531UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Toldo rayado \"Bueno, bonito y sombreado\"");
           if(c==0)return 0xD660C35420BDC833UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Toldos \u00b7 Abren Negocios");
          if(c==0)return 0x901FF98B30E67EADUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Trabajar como barista");
         if(c==0)return 0xD798A727871EB6BDUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Tomarse un descanso");
          if(c==0)return 0x604E0FF8AFE25390UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Tomar pedidos");
           if(c==0)return 0xEAC3864245CCE361UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Trabajar de camarero");
          if(c==0)return 0x076818D1F026B643UL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
   else
   {
    c=string.CompareOrdinal(source,"{0} ha publicado una rese\u00f1a {1} de {2} despu\u00e9s de visitar el negocio.");
    if(c==0)return 0xCCFEAB4D40D7145BUL;
    if(c<0)
    {
     c=string.CompareOrdinal(source,"Ver");
     if(c==0)return 0x6A819CB775D33DEDUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"Valor \u00a7{0}");
      if(c==0)return 0xB29B1123A8AB5AA6UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Tu pelo y tu rostro son el lienzo con el que yo juego...");
       if(c==0)return 0xDAC3FD8C61959BAEUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Tu negocio ha alcanzado el nivel m\u00e1ximo.");
        if(c==0)return 0xB422585521232638UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Transferir propiedad del solar");
         if(c==0)return 0x7A66D6D64ADF5DC8UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Trabajar en la cocina");
          if(c==0)return 0x177236CC294B91CCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Trabajar en el jard\u00edn");
           if(c==0)return 0x08D54EEF5FC7F489UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Trapicheante de poca monta");
          if(c==0)return 0x3A4E7E80DFCABD54UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Transmitir...");
           if(c==0)return 0x255AA4207461C922UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Tu negocio no tiene clientes.");
         if(c==0)return 0x9CE2CCD7513469B5UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Tu negocio ha recibido una rese\u00f1a positiva.");
          if(c==0)return 0xAC0CF4807B5A9CB2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Tu negocio ha recibido una rese\u00f1a negativa.");
           if(c==0)return 0x39217E7EB86B3148UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Tu negocio no tiene empleados.\nContrata desde Negocio\u2026 en el tel\u00e9fono o la computadora.");
          if(c==0)return 0x3B19800CA7FB089FUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Unirse a hacer \u00f1iqui \u00f1iqui");
        if(c==0)return 0xF29AB00BB5B025EEUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Un objeto del mod contiene mercanc\u00edas nativas que no se han podido conservar.");
         if(c==0)return 0xB8D28A209FD422B4UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Turkey");
          if(c==0)return 0xDF4DC0887351DAC5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Tu unidad dom\u00e9stica no tiene solares comunitarios disponibles para abrir un negocio.");
           if(c==0)return 0x827C329DE7677AD6UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Uniformes guardados del negocio");
          if(c==0)return 0x57DB73216481A3E0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Unidad dom\u00e9stica");
           if(c==0)return 0xB557C571CC847115UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Utilizar cup\u00f3n");
         if(c==0)return 0xCCB7254D216E07C6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Usa ofbdebug on u ofbdebug off.");
          if(c==0)return 0x586C4AAA035D4E8CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Unirse para ir a por un beb\u00e9");
           if(c==0)return 0xF5B722B448DDBA9CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Valor del negocio: \u00a7{0}");
          if(c==0)return 0x5BD25E92B4B080AEUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"Vending Machine - Cookies");
       if(c==0)return 0x1D32F53F1F6A77C8UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Vender art\u00edculos");
        if(c==0)return 0xEBEB7F53DBA95EACUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Vello corporal");
         if(c==0)return 0x3244E8C8D464959EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"VeggiStuf");
          if(c==0)return 0xAF113266DAC89F2AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Valor: {0}");
           if(c==0)return 0x1EAE5EE031DCBA01UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Vender a precio de coste");
          if(c==0)return 0xB719DB425BAFA500UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Vendedor de limonada");
           if(c==0)return 0x2B759EAC64A45FDBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Vending Machine - Candy");
         if(c==0)return 0x0771103CDD5DFEE7UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Vending Machine - Blue Drink");
          if(c==0)return 0xACC224E073B5BEA7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Vender cambio de imagen a...");
           if(c==0)return 0x21B3BC3B2FAFAC63UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Vending Machine - Chips");
          if(c==0)return 0x9BDE6FAE570E7F0BUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Venta b\u00e1sica");
        if(c==0)return 0xAF968FD4EF50499EUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Vending Machine - Pink Drink");
         if(c==0)return 0xFF70A86017119186UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Vending Machine - Nuts");
          if(c==0)return 0x448BE17C68BCA7C9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Vending Machine - Green Drink");
           if(c==0)return 0x98534B9BC642D4EBUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Venta agresiva");
          if(c==0)return 0xD12C277DDA1154FBUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Vending Machine - Yellow Drink");
           if(c==0)return 0x307440A6B19589A7UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ventas...");
         if(c==0)return 0x085AD60102CE5772UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ventas");
          if(c==0)return 0x9B296FB24FB0E7BEUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ventaja del negocio");
           if(c==0)return 0x8E6E848826134688UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ventas: {0} \u00b7 Sueldos pagados: \u00a7{1}");
          if(c==0)return 0x2B632FD3C3F4564DUL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"Zona {0}");
      if(c==0)return 0x18C10126691AF43EUL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"Vista de detalle");
       if(c==0)return 0xE3254BCD5776117DUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"Versi\u00f3n 0.29.5 cargada. Usa ofbdebug on para registrar el diagn\u00f3stico completo y ofbdebug off para cerrarlo.");
        if(c==0)return 0xADA07BB7920D07A6UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Ver inf. del negocio del solar");
         if(c==0)return 0xA5AAD3A93FA529ECUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ver cuerpo entero");
          if(c==0)return 0x9B59C2C453FF9189UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ver contenido");
           if(c==0)return 0xAEACA11983942D36UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Ver rostro");
          if(c==0)return 0xD9E86FD44C7E8DB1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Ver movimientos");
           if(c==0)return 0xAC7222976C147E19UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Vista 3D no disponible. Puedes continuar eligiendo ropa.");
         if(c==0)return 0xD32385FB33E025C2UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Virgo");
          if(c==0)return 0xFD3A4CA12A95DA5DUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Versi\u00f3n {0} cargada. Usa ofbdebug on para registrar el diagn\u00f3stico completo y ofbdebug off para cerrarlo.");
           if(c==0)return 0xC2F6B59316F1CAF3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Vista de cuerpo entero");
          if(c==0)return 0x617BA8EBC4E5141EUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"Vuelve a consultar para buscar candidatos.");
        if(c==0)return 0xD61FD2EC560C8C16UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"Volver");
         if(c==0)return 0xA600C64489DF85B9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Vitrina vac\u00eda");
          if(c==0)return 0x61641621A3F73A5FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Vista lateral / frontal");
           if(c==0)return 0xB80593E48C27C870UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Volver al trabajo");
          if(c==0)return 0x1D06B2AC892F8547UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Volver al podio");
           if(c==0)return 0x52E9D8E6D3AB28C4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"Ya has visto muchas ventas y conoces los secretos que hacen que la gente se lleve la mano al bolsillo. \u00a1Ahora disfrutar\u00e1s de una mejora en la eficacia de tus interacciones de ventas sobre los clientes!");
         if(c==0)return 0xFBD86D2750BDF7D3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"Ya has contratado al m\u00e1ximo n\u00famero de empleados que puede tener tu tienda. Si quieres contratar a este Sim, primero tendr\u00e1s que darle la patada a alg\u00fan otro.");
          if(c==0)return 0x7C4CFC57CA429E38UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"Wear\u2019s the Sale?");
           if(c==0)return 0xD956451A35270C1FUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"Zona");
          if(c==0)return 0x55BC9DF7B55AB3CFUL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"nivel plata");
       if(c==0)return 0xD16575E4225EF19AUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"hoy no quiere venir; s\u00fabele el sueldo o mejora vuestra relaci\u00f3n");
        if(c==0)return 0x803D035500A4B296UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"este mundo");
         if(c==0)return 0x190034949F5E9F6EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"desfavorable");
          if(c==0)return 0x330CC3F071F58F26UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"bajo");
           if(c==0)return 0x1488120628BC7C08UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"favorable");
          if(c==0)return 0xA1246BF8721FFAD0UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"est\u00c3\u00a1 cumpliendo otro trabajo");
           if(c==0)return 0xFBDC6B9B5CC66EE3UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"nivel bronce");
         if(c==0)return 0xE25E6B80D414A042UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"necesita descansar {0} min m\u00c3\u00a1s");
          if(c==0)return 0xCCCF3E6D985370F8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"la partida");
           if(c==0)return 0x4E36102069CF4B02UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"nivel oro");
          if(c==0)return 0x73A42158110B7308UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"{0} / {1}");
        if(c==0)return 0x8FFF15B499715A96UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"{0} ({1} de {2})");
         if(c==0)return 0xA526AB2CCC0220CCUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0}\n{1}\nConsume un punto de ventaja.");
          if(c==0)return 0x2C877D28DC6030E1UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"sobre");
           if(c==0)return 0x77C80332D87B5986UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0} (\u00a7{1})");
          if(c==0)return 0xF13988161F3B485DUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"{0} ha aceptado tu atenci\u00f3n sobre el producto.");
         if(c==0)return 0x918DA8F4E5BB8605UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0} deja {1} para ir tras su trabajo de ensue\u00f1o.");
          if(c==0)return 0xF76016DE039CD621UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} acepta el aumento y se queda en {1}.");
           if(c==0)return 0x42803904D4EA4E92UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0} ha obtenido el premio \u00abLo mejor de lo mejor\u00bb por la experiencia del cr\u00edtico.");
          if(c==0)return 0x46F97DFB577EBF1BUL;
          return 0;
         }
        }
       }
      }
     }
    }
    else
    {
     c=string.CompareOrdinal(source,"\u00a1Felicidades! \u00c9ste es el primer simole\u00f3n ganado por {0} a trav\u00e9s de {1}. Se ha colocado en el inventario de {0}. \u00a1Exhibe este premio con orgullo para que todos lo vean!");
     if(c==0)return 0x1E1E489FC0AB7D1EUL;
     if(c<0)
     {
      c=string.CompareOrdinal(source,"{0} \u00b7 \u00a7{1} por casilla \u00b7 arrastra para construir; Ctrl para borrar");
      if(c==0)return 0x5C69DDB766683041UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"{0} recibi\u00f3 una propuesta para su trabajo de ensue\u00f1o: {1}. Le interesa mucho y presenta su renuncia.");
       if(c==0)return 0xBFDB6FF83D55C8DDUL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"{0} no ha aceptado la propuesta de venta.");
        if(c==0)return 0x5587D94DF4E95B92UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"{0} ha renunciado por las condiciones laborales.");
         if(c==0)return 0x322791F389D26013UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0} ha rechazado la sugerencia.");
          if(c==0)return 0xC35054FA8368AFE5UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} ha rechazado la oferta de cambio de imagen.");
           if(c==0)return 0x282620131D6FBC65UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0} no cambia de opini\u00f3n y deja {1} para ir tras su trabajo de ensue\u00f1o.");
          if(c==0)return 0x7A8AD1B2F2CAF542UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} min atr\u00e1s");
           if(c==0)return 0xEF8165730D83A0B4UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"{0} no tiene insignias de talento.");
         if(c==0)return 0x8D603A4403A603FBUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0} no tiene dinero suficiente para este producto.");
          if(c==0)return 0x5231B9E9EB28AAFCUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} no puede pagar este cambio de imagen.");
           if(c==0)return 0xB6113B76484C579BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0} prendas en la cesta");
          if(c==0)return 0x8D5DA672CA73AD58UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"{0} \u00b7 nivel {1}");
        if(c==0)return 0x5C59009521A19B0AUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"{0} va a considerar la ropa sugerida.");
         if(c==0)return 0x32945DAFB2FB4869UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0} se jubila y deja el negocio.");
          if(c==0)return 0x7FA39A8D898A1B1BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} se deja convencer y se queda en {1}.");
           if(c==0)return 0xBDA6C95DC2635120UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0} ya tiene un trabajo. \u00bfSeguro que quieres darle uno nuevo a este Sim?");
          if(c==0)return 0xD493E009D0FBAD00UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} ya tiene un trabajo. Contratar a Sims que ya tienen empleo har\u00e1 que lo pierdan. \u00bfQuieres continuar?");
           if(c==0)return 0xC5832EAF4EAA1711UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"{0} \u00b7 {1} \u00b7 rango {2} \u00b7 {3}");
         if(c==0)return 0x49A2C130433050F6UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0} \u00b7 {1} \u00b7 rango {2}");
          if(c==0)return 0xE3421476AFD37AB8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} \u00b7 {1}\n{2} / 1000 puntos{3}");
           if(c==0)return 0x7230FC513729B14BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0} \u00b7 {1}% del precio de proveedor");
          if(c==0)return 0x82509789B810CD72UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"\u00a1A la calle!");
       if(c==0)return 0x0AE61416389FD8B6UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"{0}Estilismo");
        if(c==0)return 0xCCFA4141FD28D09DUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"{0}: dejar de encargarse");
         if(c==0)return 0x6D6A250967CD5C5EUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0}% {1} coste mayorista");
          if(c==0)return 0x61E35EF95FB06829UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0} \u00b7 \u00a7{1} por casilla \u00b7 arrastra; Ctrl para borrar");
           if(c==0)return 0xCC57BC78111DC571UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0}Entrada por tiempo");
          if(c==0)return 0xCC8143B3737A3DD9UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0}: encargarse del negocio");
           if(c==0)return 0x818D06F0A083F789UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"{0}No se reconoce una mesa con sillas de comedor o una barra con taburetes acoplados. Activa ofbdebug on para registrar el diagn\u00f3stico de mesas.");
         if(c==0)return 0x1803BC3AC78139B9UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"{0}La carta no contiene platos disponibles.");
          if(c==0)return 0x34201FE636F52E6CUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"{0}Falta la cocina comercial \u2014 Abren Negocios.");
           if(c==0)return 0x35CD2D603F908529UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"{0}Restaurante");
          if(c==0)return 0xA042EE6F1763E3B8UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"\u00a1Bien hecho! \u00a1La creciente fama de tu comercio te ha reportado esta bonificaci\u00f3n por parte de tus proveedores!");
        if(c==0)return 0x3B0C171B58FE70CDUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"\u00a1Adelante, equipo!");
         if(c==0)return 0x28C8D58F281FF0EEUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00a1Abrir aquel negocio fue emocionante! Quiero abrir m\u00e1s negocios.");
          if(c==0)return 0xFCD88E6C71FDE17AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a1A tus proveedores les encanta presumir de que eres cliente suyo! Disfruta de este descuento adicional sobre el coste de tus compras al por mayor.");
           if(c==0)return 0x320699B7C9510461UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00a1Bestial! \u00a1Tu astucia empresarial te ha hecho ganar este premio en efectivo de la C\u00e1mara Local de Comercio!");
          if(c==0)return 0xE6E287A8FE0342CCUL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"\u00a1Felicidades! Tu reputaci\u00f3n como magnate se est\u00e1 extendiendo y, gracias a ella, \u00a1has ganado este premio en met\u00e1lico de la Asociaci\u00f3n Sim de Empresarios!");
         if(c==0)return 0x0371800DCEE31DCCUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00a1Eres capaz de hacer que la gente d\u00e9 lo mejor de s\u00ed misma tan s\u00f3lo con un discurso enardecedor! \"Hablar.../Discurso motivacional\" dotar\u00e1 a otros Sims del potencial necesario para aumentar su talento durante un intervalo de tiempo. \"\u00a1Gente, hag\u00e1moslo!\"");
          if(c==0)return 0x993FA8E11CC7287BUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a1Buen trabajo! \u00a1Por recomendaci\u00f3n de algunos de tus clientes, has ganado el premio LeTourneau, concedido a los empresarios noveles!");
           if(c==0)return 0x5EA44E5E57D2CA14UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00a1Felicidades! \u00a1{0} empezar\u00e1 a trabajar de inmediato! No olvides asignarle una tarea al personal reci\u00e9n incorporado.");
          if(c==0)return 0xC88EF57E64E88F57UL;
          return 0;
         }
        }
       }
      }
     }
     else
     {
      c=string.CompareOrdinal(source,"\u00bfComprar {0} por \u00a7{1}?");
      if(c==0)return 0x92DAD8B2BE0F82F2UL;
      if(c<0)
      {
       c=string.CompareOrdinal(source,"\u00a1Tu primer simole\u00f3n! {0} acaba de realizar su primera venta.");
       if(c==0)return 0x2BF4A93B5B836915UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"\u00a1Sobresaliente! La popularidad de tu negocio se ha disparado hasta hacerte ganar esta subvenci\u00f3n de la Fundaci\u00f3n Will Wright por el Progreso Econ\u00f3mico.");
        if(c==0)return 0x5D7CE6A4EA140D08UL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"\u00a1La popularidad de tu negocio est\u00e1 en alza, lo que te da ventaja en el trato con los mayoristas! \u00a1Ahora puedes comprar a precios mucho m\u00e1s reducidos!");
         if(c==0)return 0x34A141394E772045UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00a1Ir a la tienda a recoger una nueva mascota es una gran experiencia! La emoci\u00f3n del animal y la cara de su nuevo due\u00f1o son dos de las mayores alegr\u00edas de la vida. Si la mascota pudiera decir \"libertad\", seguro que lo har\u00eda. Pero, como que no puede, simplemente saltar\u00e1 de un lado a otro y ara\u00f1ar\u00e1 cari\u00f1osamente su nuevo sill\u00f3n. Resuelva estas situaciones con los estantes de Perrer\u00edas, \u00a1los mejores expositores de mascotas!");
          if(c==0)return 0xC1E5E41BD1C59C60UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a1Hurra! \u00a1Has alcanzado un nivel de dominio de las ventas que casi parece cosa de brujas! Ahora puedes utilizar la interacci\u00f3n \"Ventas... Manipular\" para que tus clientes compren como si les fuese la vida en ello.");
           if(c==0)return 0x974CC2005EEF332AUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00a1Se est\u00e1 corriendo la voz sobre la continua mejora de tus dotes empresariales! \u00a1Ahora disfrutar\u00e1s de una mayor ventaja inicial en todas tus nuevas relaciones!");
          if(c==0)return 0x59AAA22FBA090BD8UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a1La verdad es que vale la pena llevar un negocio de \u00e9xito! Me pregunto d\u00f3nde colocar\u00e9 el premio...");
           if(c==0)return 0x551548852CDBBD2BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"\u00a1Te has dado cuenta de lo importante que es conocer a la gente que otros conocen! Ahora puedes usar la interacci\u00f3n \"Hablar...Red social\" para conocer instant\u00e1neamente a todos los conocidos de otro Sim... \u00a1Y, adem\u00e1s, con una bonificaci\u00f3n inicial en esas relaciones!");
         if(c==0)return 0xB67339A2B19E87FCUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00a1Ta-ch\u00e1n! \u00a1Tu creciente fama como propietario de un negocio ha llevado a tus proveedores a ofrecerte un descuento en futuras compras!");
          if(c==0)return 0x91AEC80E3298E62AUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a1Somos una pi\u00f1a!");
           if(c==0)return 0x126EBF283C13B60CUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00a1Tu capacidad para acumular influencia es asombrosa! Llevas el liderazgo en la sangre: cuando consigas influencia por realizar deseos, obtendr\u00e1s m\u00e1s que nunca. \u00a1Empieza a dar \u00f3rdenes a tus subordinados!");
          if(c==0)return 0x1BBD3B751F29FF24UL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"\u00abLo mejor de lo mejor\u00bb\n{0}\nConcedido por una rese\u00f1a favorable del cr\u00edtico comercial y una fidelidad de al menos tres estrellas.");
        if(c==0)return 0x5A1267394B7FF69FUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"\u00a70 en total");
         if(c==0)return 0x3C6C045060BF4BBBUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00a1Vivan los beneficios! \u00a1Gracias a tu talento comercial, eres capaz de negociar costes de compra al por mayor todav\u00eda menores!");
          if(c==0)return 0xD90A4DDDEC8B5213UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a1Tus dotes sociales han llegado a ser fabulosas! Ahora puedes usar la interacci\u00f3n \"Hablar...Red supersocial\" para conocer instant\u00e1neamente a todos los conocidos de otro Sim... \u00a1Y, adem\u00e1s, con una superbonificaci\u00f3n inicial en esas relaciones!");
           if(c==0)return 0xDA437D7583A8ABB1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00a7{0} en total");
          if(c==0)return 0x13E1BBD99DEE34ECUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00a7{0}");
           if(c==0)return 0xCBE097280D4C05E1UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"\u00bfAceptar la propuesta de compra?");
         if(c==0)return 0x8035DF055269443DUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00bfAceptar la propuesta de comer aqu\u00ed?");
          if(c==0)return 0xAE9182F5C7AA17E7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00ab{0}\u00bb y su solar pertenecen ahora a {1}.");
           if(c==0)return 0xEECD1EA54E0BF389UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00bfCerrar definitivamente {0}? Se liquidar\u00e1n los salarios y se retirar\u00e1n las etiquetas de venta. Tus objetos y el solar se conservar\u00e1n.");
          if(c==0)return 0x5B29E8D0E410AE64UL;
          return 0;
         }
        }
       }
      }
      else
      {
       c=string.CompareOrdinal(source,"\u00bfQuieres poner en marcha un negocio en casa que sea propiedad de {0}? Para abrir un negocio en un solar comunitario de tu propiedad, usa Bienes Inmuebles en una computadora.");
       if(c==0)return 0x06C6170938548700UL;
       if(c<0)
       {
        c=string.CompareOrdinal(source,"\u00bfElegir prendas para comprar por \u00a7{0} cada una?");
        if(c==0)return 0x179DCA66701785FBUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"\u00bfDespedir a este empleado y liquidar su salario pendiente?");
         if(c==0)return 0x320DF68C48E92752UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00bfC\u00f3mo quieres gestionar la ropa en esta partida?\n\nRopa adquirida: colecci\u00f3n compartida por hogar, compra de prendas en tiendas y selecci\u00f3n sin CAS desde las c\u00f3modas. La ropa actual se conserva.\n\nCAS normal: conserva el sistema habitual de Los Sims 3.");
          if(c==0)return 0x5C5D1FBF89C5F09FUL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00bfCu\u00e1ntos puntos de extras de negocio quieres a\u00f1adir a \u00ab{0}\u00bb?");
           if(c==0)return 0xF09E6E1165D479CAUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00bfDuda? \u00bfNo logra decidirse? No es problema... He aprendido todo lo que hace falta sobre el juego de las ventas.");
          if(c==0)return 0x43D85198CDEB0849UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00bfDespedir a {0} y liquidar su salario pendiente?");
           if(c==0)return 0x8A7FC6E76E1DB3ACUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"\u00bfPuedo ayudarle?");
         if(c==0)return 0xE338E9B5CAFC8AE3UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00bfPrescindir de {0} en buenos t\u00e9rminos y liquidar su salario pendiente?");
          if(c==0)return 0x7745F25EF3A7A3D2UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00bfLe apetece un cambio? \u00bfNo se siente satisfecho con su imagen? \u00bfEs el t\u00edpico feo (o fea)? El centro de maquillaje \"Patito feo\" le resolver\u00e1 todos esos molestos problemas de imagen en un periquete: la belleza est\u00e1 a su alcance. Tal y como todas las revistas le hab\u00edan prometido, disfrutar\u00e1 de un pelo que ser\u00e1 la envidia del pr\u00f3jimo y un rostro que nadie podr\u00e1 olvidar. \"Patito feo\": ideal para esa... cosa... de su cara.");
           if(c==0)return 0x12F9B52B662DA0F2UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00bfQuieres incorporar esta mascota a tu unidad dom\u00e9stica?");
          if(c==0)return 0x88AF4048466C9FFAUL;
          return 0;
         }
        }
       }
       else
       {
        c=string.CompareOrdinal(source,"\u00c1nimo individual, discurso y recuperaci\u00f3n del equipo");
        if(c==0)return 0xF9CAD1461613675AUL;
        if(c<0)
        {
         c=string.CompareOrdinal(source,"\u00bfSeguro que quieres abrir un negocio en {0}?");
         if(c==0)return 0x718439D24B502E1AUL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00bfSeguro que quieres abrir un negocio en este solar?");
          if(c==0)return 0x6ED8CBC9EA8024F7UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00bfRetirar {0}? Se conservar\u00e1n el solar y sus objetos.");
           if(c==0)return 0xF847A4FF8C5495C8UL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00bfSeguro que quieres transferir \u00ab{0}\u00bb y su solar a {1}? No recibir\u00e1s nada a cambio y no se puede deshacer.");
          if(c==0)return 0xB3D822C5807D26A2UL;
          return 0;
         }
        }
        else
        {
         c=string.CompareOrdinal(source,"\u00d3rdenes del propietario");
         if(c==0)return 0xE33168801BD601D0UL;
         if(c<0)
         {
          c=string.CompareOrdinal(source,"\u00c9ste es el primer simole\u00f3n ganado en {0} por {1}.");
          if(c==0)return 0x6A10208862E02032UL;
          if(c<0)
          {
           c=string.CompareOrdinal(source,"\u00c1nimo, inter\u00e9s, comprador potencial y persuasi\u00f3n");
           if(c==0)return 0xAD77A599D34D2F6BUL;
           return 0;
          }
          else
          {
           return 0;
          }
         }
         else
         {
          c=string.CompareOrdinal(source,"\u00daltima consulta: {0}");
          if(c==0)return 0x9D0B2B867580CF5CUL;
          return 0;
         }
        }
       }
      }
     }
    }
   }
  }
 }
}
