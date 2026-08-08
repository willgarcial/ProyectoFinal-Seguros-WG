using System;
using System.Data;
using System.IO;
using System.Globalization;

class wg_Program
{
    static void Main(string[] args)
    {
        wg_DatabaseConnection wg_db = wg_DatabaseConnection.wg_GetInstance();

        wg_CargarDatosIniciales(wg_db);
        wg_CargarRamosIniciales(wg_db);

        bool wg_salir = false;
        while (!wg_salir)
        {
            Console.Clear();
            Console.WriteLine("===== SISTEMA INTEGRAL DE SEGUROS =====");
            Console.WriteLine("1. poliza");
            Console.WriteLine("2. siniestro");
            Console.WriteLine("3. reaseguro");
            Console.WriteLine("4. contabilidad");
            Console.WriteLine("5. consultas reportes");
            Console.WriteLine("6. salir");
            Console.Write("\nSeleccione una opción: ");

            string wg_opcionMenu = Console.ReadLine();
            switch (wg_opcionMenu)
            {
                case "1": wg_EmitirPoliza(wg_db); break;
                case "2": wg_RegistrarSiniestro(wg_db); break;
                case "3": wg_ListarReaseguros(wg_db); break;
                case "4": wg_ContabilidadCentralizada(wg_db); break;
                case "5": wg_SubMenuReportes(wg_db); break;
                case "6": wg_salir = true; break;
                default:
                    Console.WriteLine("Opción no válida.");
                    Console.ReadLine();
                    break;
            }
        }
    }

    // --- CARGAS INICIALES (CSV -> SQL) ---
    static void wg_CargarDatosIniciales(wg_DatabaseConnection wg_db)
    {
        try
        {
            using (StreamReader wg_lectorArchivo = new StreamReader("clientes.csv"))
            {
                string wg_lineaLeida;
                bool wg_esEncabezado = true;
                while ((wg_lineaLeida = wg_lectorArchivo.ReadLine()) != null)
                {
                    if (wg_esEncabezado) { wg_esEncabezado = false; continue; }
                    string[] wg_datosCliente = wg_lineaLeida.Split(',');
                    if (wg_db.wg_ExecuteQuery($"SELECT Cedula FROM Clientes WHERE Cedula = '{wg_datosCliente[0]}'").Rows.Count == 0)
                    {
                        wg_db.wg_ExecuteNonQuery($"INSERT INTO Clientes (Cedula, Nombre, Estado) VALUES ('{wg_datosCliente[0]}', '{wg_datosCliente[1]}', '{wg_datosCliente[2]}')");
                    }
                }
            }
        }
        catch { }
    }

    static void wg_CargarRamosIniciales(wg_DatabaseConnection wg_db)
    {
        try
        {
            using (StreamReader wg_lectorArchivo = new StreamReader("ramos.csv"))
            {
                string wg_lineaLeida;
                bool wg_esEncabezado = true;
                while ((wg_lineaLeida = wg_lectorArchivo.ReadLine()) != null)
                {
                    if (wg_esEncabezado) { wg_esEncabezado = false; continue; }
                    string[] wg_datosRamo = wg_lineaLeida.Split(',');
                    if (wg_db.wg_ExecuteQuery($"SELECT Nombre FROM Ramos WHERE Nombre = '{wg_datosRamo[0]}'").Rows.Count == 0)
                    {
                        string wg_tasaSql = Convert.ToDecimal(wg_datosRamo[1], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                        string wg_deducibleSql = Convert.ToDecimal(wg_datosRamo[2], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                        wg_db.wg_ExecuteNonQuery($"INSERT INTO Ramos (Nombre, TasaPrima, Deducible) VALUES ('{wg_datosRamo[0]}', {wg_tasaSql}, {wg_deducibleSql})");
                    }
                }
            }
        }
        catch { }
    }

    // --- MÓDULOS DE NEGOCIO ---
    static void wg_EmitirPoliza(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- EMITIR NUEVA PÓLIZA ---");
        try
        {
            Console.Write("Código Póliza: ");
            string wg_codigoPoliza = Console.ReadLine();

            Console.Write("Cédula Cliente: ");
            string wg_cedulaCliente = Console.ReadLine();

            if (wg_db.wg_ExecuteQuery($"SELECT Cedula FROM Clientes WHERE Cedula = '{wg_cedulaCliente}'").Rows.Count == 0)
                throw new wg_PolizaInvalidaException("El cliente no existe en la base de datos.");

            Console.Write("ID Ramo (1 al 5): ");
            int wg_idRamo = Convert.ToInt32(Console.ReadLine());

            DataTable wg_tablaRamo = wg_db.wg_ExecuteQuery($"SELECT TasaPrima FROM Ramos WHERE IdRamo = {wg_idRamo}");
            if (wg_tablaRamo.Rows.Count == 0)
                throw new wg_PolizaInvalidaException("El Ramo seleccionado no existe.");

            Console.Write("Monto Asegurado ($): ");
            decimal wg_montoAsegurado = Convert.ToDecimal(Console.ReadLine());

            // Instancia de entidad y cálculo de la prima
            wg_Poliza wg_nuevaPoliza = new wg_Poliza(wg_codigoPoliza, wg_cedulaCliente, wg_idRamo, wg_montoAsegurado);
            decimal wg_tasaPrima = Convert.ToDecimal(wg_tablaRamo.Rows[0]["TasaPrima"]);
            decimal wg_primaCalculada = wg_nuevaPoliza.wg_MontoAsegurado * wg_tasaPrima;

            string wg_montoAseguradoSql = wg_nuevaPoliza.wg_MontoAsegurado.ToString(CultureInfo.InvariantCulture);
            string wg_primaCalculadaSql = wg_primaCalculada.ToString(CultureInfo.InvariantCulture);
            string wg_fechaRegistroSql = DateTime.Now.ToString("yyyy-MM-dd");

            string wg_sentenciaInsertarPoliza = $"INSERT INTO Polizas (NumeroPoliza, CedulaCliente, IdRamo, MontoAsegurado, CapitalRemanente, Prima, Estado, FechaInicio) " +
                                                $"VALUES ('{wg_nuevaPoliza.wg_NumeroPoliza}', '{wg_nuevaPoliza.wg_CedulaCliente}', {wg_nuevaPoliza.wg_IdRamo}, {wg_montoAseguradoSql}, {wg_montoAseguradoSql}, {wg_primaCalculadaSql}, 'Activa', '{wg_fechaRegistroSql}')";

            if (wg_db.wg_ExecuteNonQuery(wg_sentenciaInsertarPoliza) > 0)
            {
                Console.WriteLine("\n[EXITO]: Póliza registrada correctamente en la BD.");
                Console.WriteLine($"Prima calculada: ${wg_primaCalculada:N2}");

                wg_RegistrarAsiento(wg_db, wg_codigoPoliza, "Emision", "1101", wg_primaCalculada, "3101", wg_primaCalculada);

                // Reaseguro en cascada
                if (wg_montoAsegurado > 500000m)
                {
                    decimal wg_retencionLocal = 0, wg_contratoAutomatico = 0, wg_facultativoRemanente = 0;
                    wg_MotorReaseguro.wg_CalcularCascada(wg_montoAsegurado, ref wg_retencionLocal, ref wg_contratoAutomatico, ref wg_facultativoRemanente);

                    string wg_retencionSql = wg_retencionLocal.ToString(CultureInfo.InvariantCulture);
                    string wg_contratoSql = wg_contratoAutomatico.ToString(CultureInfo.InvariantCulture);
                    string wg_facultativoSql = wg_facultativoRemanente.ToString(CultureInfo.InvariantCulture);

                    wg_db.wg_ExecuteNonQuery($"INSERT INTO Reaseguros (NumeroPoliza, Retencion, Contrato, Facultativo) VALUES ('{wg_codigoPoliza}', {wg_retencionSql}, {wg_contratoSql}, {wg_facultativoSql})");

                    Console.WriteLine("\n[Reaseguro Automático Generado y Guardado]");
                    Console.WriteLine($"- Retención: ${wg_retencionLocal:N2}\n- Contrato: ${wg_contratoAutomatico:N2}\n- Facultativo: ${wg_facultativoRemanente:N2}");

                    wg_RegistrarAsiento(wg_db, wg_codigoPoliza, "Reaseguro-Contrato", "4102", wg_contratoAutomatico, "2201", wg_contratoAutomatico);
                    wg_RegistrarAsiento(wg_db, wg_codigoPoliza, "Reaseguro-Facult", "4102", wg_facultativoRemanente, "2201", wg_facultativoRemanente);
                }
                wg_LoggerService.wg_GuardarLog($"Póliza procesada: {wg_codigoPoliza}");
            }
        }
        catch (wg_PolizaInvalidaException wg_exPersonalizada) { Console.WriteLine($"\n[DENEGADO]: {wg_exPersonalizada.Message}"); }
        catch (Exception wg_exSistema) { Console.WriteLine($"\n[ERROR]: Formato inválido o error interno. ({wg_exSistema.Message})"); }
        Console.ReadLine();
    }

    static void wg_RegistrarSiniestro(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- REGISTRO DE SINIESTRO ---");
        try
        {
            Console.Write("Código Siniestro: ");
            string wg_codigoSiniestro = Console.ReadLine();

            Console.Write("Número de Póliza Afectada: ");
            string wg_numeroPoliza = Console.ReadLine();

            Console.Write("Monto del Reclamo ($): ");
            decimal wg_montoReclamo = Convert.ToDecimal(Console.ReadLine());

            DataTable wg_tablaPoliza = wg_db.wg_ExecuteQuery($"SELECT p.CapitalRemanente, r.Deducible FROM Polizas p INNER JOIN Ramos r ON p.IdRamo = r.IdRamo WHERE p.NumeroPoliza = '{wg_numeroPoliza}'");

            if (wg_tablaPoliza.Rows.Count == 0) throw new wg_PolizaInvalidaException("La póliza no existe en la base de datos.");

            decimal wg_capitalRemanenteDisponible = Convert.ToDecimal(wg_tablaPoliza.Rows[0]["CapitalRemanente"]);
            decimal wg_deducibleDelRamo = Convert.ToDecimal(wg_tablaPoliza.Rows[0]["Deducible"]);

            if (wg_montoReclamo > wg_capitalRemanenteDisponible)
                throw new wg_PolizaInvalidaException($"El reclamo excede el remanente disponible (${wg_capitalRemanenteDisponible:N2}).");

            wg_Siniestro wg_nuevoSiniestro = new wg_Siniestro(wg_codigoSiniestro, wg_numeroPoliza, wg_montoReclamo);
            decimal wg_pagoNetoCalculado = wg_nuevoSiniestro.wg_CalcularPagoNeto(wg_deducibleDelRamo);
            decimal wg_nuevoCapitalRemanente = wg_capitalRemanenteDisponible - wg_montoReclamo;

            string wg_pagoNetoSql = wg_pagoNetoCalculado.ToString(CultureInfo.InvariantCulture);
            string wg_deducibleAplicadoSql = wg_deducibleDelRamo.ToString(CultureInfo.InvariantCulture);
            string wg_nuevoRemanenteSql = wg_nuevoCapitalRemanente.ToString(CultureInfo.InvariantCulture);
            string wg_montoReclamoSql = wg_montoReclamo.ToString(CultureInfo.InvariantCulture);

            wg_db.wg_ExecuteNonQuery($"INSERT INTO Siniestros (CodigoSiniestro, NumeroPoliza, MontoReclamo, DeducibleAplicado, PagoNeto, Estado) VALUES ('{wg_codigoSiniestro}', '{wg_numeroPoliza}', {wg_montoReclamoSql}, {wg_deducibleAplicadoSql}, {wg_pagoNetoSql}, 'Aprobado')");
            wg_db.wg_ExecuteNonQuery($"UPDATE Polizas SET CapitalRemanente = {wg_nuevoRemanenteSql} WHERE NumeroPoliza = '{wg_numeroPoliza}'");

            Console.WriteLine($"\n[EXITO]: Siniestro Aprobado. Pago Neto (menos deducible): ${wg_pagoNetoCalculado:N2}");
            Console.WriteLine($"Nuevo Capital Remanente: ${wg_nuevoCapitalRemanente:N2}");

            wg_RegistrarAsiento(wg_db, wg_codigoSiniestro, "Siniestro", "4101", wg_pagoNetoCalculado, "2101", wg_pagoNetoCalculado);
            wg_LoggerService.wg_GuardarLog($"Siniestro registrado {wg_codigoSiniestro} en póliza {wg_numeroPoliza}");
        }
        catch (wg_PolizaInvalidaException wg_exPersonalizada) { Console.WriteLine($"\n[DENEGADO]: {wg_exPersonalizada.Message}"); }
        catch (Exception wg_exSistema) { Console.WriteLine($"\n[ERROR]: Formato inválido o error interno. ({wg_exSistema.Message})"); }
        Console.ReadLine();
    }

    static void wg_ListarReaseguros(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- TABLA DE REASEGUROS ---");
        DataTable wg_tablaReaseguros = wg_db.wg_ExecuteQuery("SELECT NumeroPoliza, Retencion, Contrato, Facultativo FROM Reaseguros");

        if (wg_tablaReaseguros.Rows.Count > 0)
        {
            Console.WriteLine("{0,-15} | {1,-15} | {2,-15} | {3,-15}", "N° PÓLIZA", "RETENCIÓN", "CONTRATO", "FACULTATIVO");
            Console.WriteLine(new string('-', 68));
            foreach (DataRow wg_fila in wg_tablaReaseguros.Rows)
                Console.WriteLine("{0,-15} | {1,-15:N2} | {2,-15:N2} | {3,-15:N2}", wg_fila["NumeroPoliza"], Convert.ToDecimal(wg_fila["Retencion"]), Convert.ToDecimal(wg_fila["Contrato"]), Convert.ToDecimal(wg_fila["Facultativo"]));
        }
        else Console.WriteLine("\nNo hay reaseguros registrados en la base de datos.");
        Console.ReadLine();
    }

    static void wg_ContabilidadCentralizada(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- VERIFICACIÓN PARTIDA DOBLE ---");
        DataTable wg_tablaContabilidad = wg_db.wg_ExecuteQuery("SELECT ISNULL(SUM(MontoDebito), 0) AS TotalDebito, ISNULL(SUM(MontoCredito), 0) AS TotalCredito FROM Contabilidad");

        decimal wg_sumaDebitos = Convert.ToDecimal(wg_tablaContabilidad.Rows[0]["TotalDebito"]);
        decimal wg_sumaCreditos = Convert.ToDecimal(wg_tablaContabilidad.Rows[0]["TotalCredito"]);

        Console.WriteLine($"Total Débitos Históricos:  ${wg_sumaDebitos:N2}");
        Console.WriteLine($"Total Créditos Históricos: ${wg_sumaCreditos:N2}");

        if (wg_sumaDebitos == wg_sumaCreditos && wg_sumaDebitos > 0) Console.WriteLine("\n[INTEGRIDAD CONFIRMADA]: La partida doble es exacta.");
        else if (wg_sumaDebitos == 0) Console.WriteLine("\nNo existen transacciones contables aún.");
        else Console.WriteLine("\n[ALERTA]: Descuadre en los asientos contables.");
        Console.ReadLine();
    }

    static void wg_RegistrarAsiento(wg_DatabaseConnection wg_db, string wg_codigoTransaccion, string wg_tipoOperacion, string wg_cuentaDebito, decimal wg_montoDebito, string wg_cuentaCredito, decimal wg_montoCredito)
    {
        string wg_debitoSql = wg_montoDebito.ToString(CultureInfo.InvariantCulture);
        string wg_creditoSql = wg_montoCredito.ToString(CultureInfo.InvariantCulture);
        wg_db.wg_ExecuteNonQuery($"INSERT INTO Contabilidad (CodigoTransaccion, TipoOperacion, CuentaDebito, MontoDebito, CuentaCredito, MontoCredito) VALUES ('{wg_codigoTransaccion}', '{wg_tipoOperacion}', '{wg_cuentaDebito}', {wg_debitoSql}, '{wg_cuentaCredito}', {wg_creditoSql})");
    }

    // --- MÓDULO DE CONSULTAS Y REPORTES ---
    static void wg_SubMenuReportes(wg_DatabaseConnection wg_db)
    {
        bool wg_volver = false;
        while (!wg_volver)
        {
            Console.Clear();
            Console.WriteLine("=== CONSULTAS Y REPORTES ===");
            Console.WriteLine("1. Listar todas las pólizas (JOIN)");
            Console.WriteLine("2. Calcular total de primas recaudadas");
            Console.WriteLine("3. Filtrar siniestros por cliente");
            Console.WriteLine("4. Volver al menú principal");
            Console.Write("\nSeleccione una opción: ");

            switch (Console.ReadLine())
            {
                case "1": wg_ListarPolizas(wg_db); break;
                case "2": wg_CalcularTotalPrimas(wg_db); break;
                case "3": wg_FiltrarSiniestrosPorCliente(wg_db); break;
                case "4": wg_volver = true; break;
                default:
                    Console.WriteLine("Opción no válida.");
                    Console.ReadLine();
                    break;
            }
        }
    }

    static void wg_ListarPolizas(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- POLIZAS (JOIN SQL) ---");
        DataTable wg_tablaPolizas = wg_db.wg_ExecuteQuery(@"SELECT p.NumeroPoliza, c.Nombre, p.MontoAsegurado, p.CapitalRemanente FROM Polizas p LEFT JOIN Clientes c ON p.CedulaCliente = c.Cedula");

        if (wg_tablaPolizas.Rows.Count > 0)
        {
            Console.WriteLine("{0,-15} | {1,-20} | {2,-15} | {3,-15}", "N° PÓLIZA", "CLIENTE", "CAPITAL ($)", "REMANENTE ($)");
            Console.WriteLine(new string('-', 75));
            foreach (DataRow wg_fila in wg_tablaPolizas.Rows)
                Console.WriteLine("{0,-15} | {1,-20} | {2,-15:N2} | {3,-15:N2}", wg_fila["NumeroPoliza"], wg_fila["Nombre"], Convert.ToDecimal(wg_fila["MontoAsegurado"]), Convert.ToDecimal(wg_fila["CapitalRemanente"]));
        }
        else Console.WriteLine("\nNo hay pólizas registradas.");
        Console.ReadLine();
    }

    static void wg_CalcularTotalPrimas(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- TOTAL DE PRIMAS RECAUDADAS ---");

        string wg_sql = "SELECT ISNULL(SUM(Prima), 0) AS Total FROM Polizas";
        DataTable wg_dt = wg_db.wg_ExecuteQuery(wg_sql);

        decimal wg_totalPrimas = Convert.ToDecimal(wg_dt.Rows[0]["Total"]);

        Console.WriteLine($"\nEl monto total de las primas emitidas es: ${wg_totalPrimas:N2}");
        Console.WriteLine("\nPresione ENTER para continuar...");
        Console.ReadLine();
    }

    static void wg_FiltrarSiniestrosPorCliente(wg_DatabaseConnection wg_db)
    {
        Console.Clear();
        Console.WriteLine("--- FILTRAR SINIESTROS POR CLIENTE ---");

        Console.Write("Ingrese la Cédula del Cliente: ");
        string wg_cedula = Console.ReadLine();

        string wg_sql = $@"SELECT s.CodigoSiniestro, s.NumeroPoliza, s.MontoReclamo, s.PagoNeto, s.Estado 
                           FROM Siniestros s 
                           INNER JOIN Polizas p ON s.NumeroPoliza = p.NumeroPoliza 
                           WHERE p.CedulaCliente = '{wg_cedula}'";

        DataTable wg_dt = wg_db.wg_ExecuteQuery(wg_sql);

        if (wg_dt.Rows.Count > 0)
        {
            Console.WriteLine("\n{0,-15} | {1,-15} | {2,-15} | {3,-15} | {4,-15}", "CÓDIGO", "PÓLIZA", "RECLAMO ($)", "PAGO NETO ($)", "ESTADO");
            Console.WriteLine(new string('-', 85));
            foreach (DataRow wg_fila in wg_dt.Rows)
            {
                Console.WriteLine("{0,-15} | {1,-15} | {2,-15:N2} | {3,-15:N2} | {4,-15}",
                    wg_fila["CodigoSiniestro"], wg_fila["NumeroPoliza"],
                    Convert.ToDecimal(wg_fila["MontoReclamo"]), Convert.ToDecimal(wg_fila["PagoNeto"]),
                    wg_fila["Estado"]);
            }
        }
        else
        {
            Console.WriteLine("\nNo se encontraron siniestros registrados para la cédula ingresada.");
        }

        Console.WriteLine("\nPresione ENTER para continuar...");
        Console.ReadLine();
    }
}