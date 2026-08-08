
CREATE TABLE Clientes (
    Cedula VARCHAR(10) PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Estado VARCHAR(20) NOT NULL
);

CREATE TABLE Ramos (
    IdRamo INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(50) NOT NULL,
    TasaPrima DECIMAL(5, 4) NOT NULL,
    Deducible DECIMAL(5, 4) NOT NULL
);

CREATE TABLE Polizas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NumeroPoliza VARCHAR(20) NOT NULL UNIQUE,
    CedulaCliente VARCHAR(10) NOT NULL FOREIGN KEY REFERENCES Clientes(Cedula),
    IdRamo INT NOT NULL FOREIGN KEY REFERENCES Ramos(IdRamo),
    MontoAsegurado DECIMAL(12, 2) NOT NULL,
    CapitalRemanente DECIMAL(12, 2) NOT NULL,
    Prima DECIMAL(12, 2) NOT NULL,
    Estado VARCHAR(20) NOT NULL,
    FechaInicio DATE NOT NULL
);

CREATE TABLE Siniestros (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CodigoSiniestro VARCHAR(20) NOT NULL UNIQUE,
    NumeroPoliza VARCHAR(20) NOT NULL FOREIGN KEY REFERENCES Polizas(NumeroPoliza),
    MontoReclamo DECIMAL(12, 2) NOT NULL,
    DeducibleAplicado DECIMAL(12, 2) NOT NULL,
    PagoNeto DECIMAL(12, 2) NOT NULL,
    Estado VARCHAR(20) NOT NULL,
    FechaRegistro DATE DEFAULT GETDATE()
);

CREATE TABLE Reaseguros (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NumeroPoliza VARCHAR(20) NOT NULL FOREIGN KEY REFERENCES Polizas(NumeroPoliza),
    Retencion DECIMAL(12, 2) NOT NULL,
    Contrato DECIMAL(12, 2) NOT NULL,
    Facultativo DECIMAL(12, 2) NOT NULL
);

CREATE TABLE Contabilidad (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CodigoTransaccion VARCHAR(20) NOT NULL,
    TipoOperacion VARCHAR(50) NOT NULL,
    CuentaDebito VARCHAR(20) NOT NULL,
    MontoDebito DECIMAL(12, 2) NOT NULL,
    CuentaCredito VARCHAR(20) NOT NULL,
    MontoCredito DECIMAL(12, 2) NOT NULL,
    FechaRegistro DATETIME DEFAULT GETDATE()
);

CREATE TABLE LogsAuditoria (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FechaHora DATETIME DEFAULT GETDATE(),
    TipoEvento VARCHAR(50) NOT NULL,
    Descripcion VARCHAR(MAX) NOT NULL
);