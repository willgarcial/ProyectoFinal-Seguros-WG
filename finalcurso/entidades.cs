using System;


public class wg_Poliza
{
    private string wg_numeroPoliza;
    private string wg_cedulaCliente;
    private int wg_idRamo;
    private decimal wg_montoAsegurado;

    public string wg_NumeroPoliza { get { return wg_numeroPoliza; } set { wg_numeroPoliza = value; } }
    public string wg_CedulaCliente { get { return wg_cedulaCliente; } set { wg_cedulaCliente = value; } }
    public int wg_IdRamo { get { return wg_idRamo; } set { wg_idRamo = value; } }

    public decimal wg_MontoAsegurado
    {
        get { return wg_montoAsegurado; }
        set
        {
            if (value <= 0 || value > 200000000)
                throw new wg_PolizaInvalidaException("El monto asegurado debe ser mayor a 0 y estar dentro de los límites del sistema.");
            wg_montoAsegurado = value;
        }
    }

    public wg_Poliza(string wg_num, string wg_cedula, int wg_ramo, decimal wg_monto)
    {
        wg_NumeroPoliza = wg_num;
        wg_CedulaCliente = wg_cedula;
        wg_IdRamo = wg_ramo;
        wg_MontoAsegurado = wg_monto;
    }
}

public class wg_Siniestro
{
    private string wg_codigoSiniestro;
    private string wg_numeroPoliza;
    private decimal wg_montoReclamo;

    public string wg_CodigoSiniestro { get { return wg_codigoSiniestro; } set { wg_codigoSiniestro = value; } }
    public string wg_NumeroPoliza { get { return wg_numeroPoliza; } set { wg_numeroPoliza = value; } }
    public decimal wg_MontoReclamo { get { return wg_montoReclamo; } set { wg_montoReclamo = value; } }

    public wg_Siniestro(string wg_codigo, string wg_poliza, decimal wg_reclamo)
    {
        wg_CodigoSiniestro = wg_codigo;
        wg_NumeroPoliza = wg_poliza;
        wg_MontoReclamo = wg_reclamo;
    }

    public decimal wg_CalcularPagoNeto(decimal wg_deducible)
    {
        return wg_MontoReclamo - (wg_MontoReclamo * wg_deducible);
    }
}

public class wg_MotorReaseguro
{
    public static void wg_CalcularCascada(decimal wg_capital, ref decimal wg_retencion, ref decimal wg_contrato, ref decimal wg_facultativo)
    {
        decimal wg_LIMITE = 500000m;
        decimal wg_calcRet = wg_capital * 0.10m;

        wg_retencion = (wg_calcRet > wg_LIMITE) ? wg_LIMITE : wg_calcRet;
        wg_contrato = wg_capital * 0.20m;
        wg_facultativo = wg_capital - wg_retencion - wg_contrato;
    }
}