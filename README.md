[readme_para_github.md](https://github.com/user-attachments/files/36841686/readme_para_github.md)
# 💊 Gestión de Antimicrobianos 2026

Sistema de escritorio desarrollado en **VB.NET (Windows Forms)** con base de datos **SQLite** para el control regulatorio, registro de entradas y salidas, monitoreo **AWaRe (OMS/COFEPRIS)** y generación de bitácoras oficiales de medicamentos antibióticos (Grupo IV).

Diseñado con una interfaz moderna estilo **Fluent Design**, transiciones suaves, gráficos vectoriales GDI+ y soporte completo para importación/exportación inteligente de datos mediante CSV.

---

## 📋 Características Principales

* **🏠 Panel de Inicio Dinámico:** Membrete personalizable con logotipo de la farmacia, dirección, responsable sanitario y accesos rápidos para capturas e importaciones.
* **📥 Control de Entradas (Facturas):** Registro detallado de compras a proveedores con cálculo automático de existencias, saldos, lotes, caducidades y vinculación fiscal (RFC y dirección).
* **📤 Control de Salidas (Recetas):** Registro de dispensación con trazabilidad completa del médico prescriptor (Cédula profesional, nombre, domicilio y teléfono) y tipo de movimiento/folio.
* **📦 Inventario en Tiempo Real:** Catálogo maestro actualizado automáticamente con cada entrada, salida o reversión transaccional.
* **🩺 Padrón de Médicos y 🚚 Proveedores:** Directorios completos con búsqueda instantánea en tiempo real desde la barra superior de cada módulo.
* **📊 Módulo AWaRe (OMS / COFEPRIS):**
  * Clasificación automática del consumo en **Acceso (Access)**, **Vigilancia (Watch)** y **Reserva (Reserve)**.
  * Tarjetas KPI dinámicas e indicador visual de cumplimiento de la **meta recomendada por la OMS ($\ge 60\%$ en grupo Acceso)**.
  * Gráfico porcentual interactivo con línea de meta y renderizado anti-aliasing.
  * Impresión de informe oficial paginado.
* **🖨 Generador de Bitácoras Oficiales y Kardex:**
  * Reportes mensuales para **Entradas**, **Salidas** y **Kardex Combinado**.
  * Agrupación automática por código de medicamento, encabezados con badges AWaRe a color, logotipo proporcional y espacio para firma del Responsable Sanitario.
* **📁 Importación y Exportación CSV Inteligente:**
  * Detección automática de codificación (`UTF-8` / `Windows-1252`), delimitadores (`,`, `;`, `TAB`) y tabla destino por encabezados.
  * Normalización automática de categorías AWaRe y pre-validación de filas antes de modificar la base de datos.
  * Exportación directa de cualquier tabla visible a CSV compatible con Excel.
* **🔐 Seguridad, Usuarios y Respaldos:**
  * Sistema de activación por licencia y pantalla de inicio de sesión (`FormLogin`).
  * Control de roles (**Administrador** / Estándar) para acciones sensibles como revertir movimientos, eliminar registros, gestionar usuarios o respaldar datos.
  * Respaldo y restauración en un solo paso usando la API nativa `BackupDatabase` de SQLite.

---

## 🛠️ Requisitos y Tecnologías

| Componente | Especificación |
| :--- | :--- |
| **Lenguaje / Framework** | VB.NET (.NET Windows Forms) |
| **Base de Datos** | SQLite 3 (`System.Data.SQLite`, modo `WAL`) |
| **Gráficos e Impresión** | GDI+ (`System.Drawing.Drawing2D`, `PrintDocument`) |
| **Codificación CSV** | `Microsoft.VisualBasic.FileIO` + `System.Text.Encoding.CodePages` |
| **Sistema Operativo** | Windows 10 / 11 (con permisos de escritura en disco) |

---

## 🗄️ Arquitectura de la Base de Datos

Al iniciar la aplicación, el sistema crea y verifica automáticamente el archivo **`BaseDatos.db`** en:
```text
C:\Gestion de Antimicrobianos\BaseDatos.db
```
*(Si el usuario no cuenta con permisos de escritura en `C:\`, el sistema utiliza automáticamente como respaldo `%LOCALAPPDATA%\Gestion de Antimicrobianos\`).*

### Tablas Principales
* **`Inventario`** — `Codigo (PK)`, `Generico`, `Distintivo`, `Presentacion`, `AWARE`, `ExistenciaActual`
* **`Entradas`** — `Id (PK)`, `Fecha`, `Codigo`, `Generico`, `Distintivo`, `Presentacion`, `AWARE`, `Lote`, `Caducidad`, `Existencia`, `Surtido`, `Saldo`, `Factura`, `Proveedor`, `RFC`, `Direccion`
* **`Salidas`** — `Id (PK)`, `Fecha`, `Codigo`, `Generico`, `Distintivo`, `Presentacion`, `AWARE`, `Lote`, `Caducidad`, `Existencia`, `Surtido`, `Saldo`, `Movimiento`, `Folio`, `Cedula`, `Nombre`, `Direccion`, `Telefono`
* **`Proveedores`** — `Proveedor (PK)`, `RFC`, `Direccion`
* **`Medicos`** — `Cedula (PK)`, `NombreMed`, `Calle`, `NoInt`, `NoExt`, `Colonia`, `Ciudad`, `Estado`, `CP`, `Pais`, `Tel`
* **`Configuracion`** — `Id (PK)`, `NombreFarmacia`, `Direccion`, `Responsable`, `RutaLogo`
* **`Usuarios`** — `Id (PK)`, `Usuario (UNIQUE)`, `Password`, `Nombre`, `Rol`

> **Credenciales iniciales por defecto:**
> * **Usuario:** `admin`
> * **Contraseña:** `admin`
> * **Rol:** `ADMIN`
> *(Se recomienda cambiar la contraseña desde **Configuración → Administrar Usuarios y Permisos** tras el primer inicio de sesión).*

---

## 📂 Estructura de Vistas en `Form1.vb`

1. **Variables globales y paleta de colores Fluent**
2. **Inicialización, permisos de ruta, licencia y login**
3. **Motor de dibujo GDI+ (botones redondeados, bordes suaves y anti-aliasing)**
4. **Animación del indicador lateral del menú y transiciones *Fade In / Fade Out***
5. **Pantalla de Inicio y membrete dinámico**
6. **Módulo de Configuración, logotipo, usuarios y respaldos SQLite**
7. **Contenedor de tablas con buscador en vivo, exportación e importación CSV**
8. **Renderizado personalizado de `DataGridView` (badges AWaRe y botones vectoriales)**
9. **Módulo AWaRe (KPIs, gráfico proporcional e informe imprimible)**
10. **Generador de Reportes Oficiales (Entradas, Salidas y Kardex)**
11. **Motor inteligente de importación CSV con transacciones seguras**
12. **Eventos de eliminación y reversión con impacto en inventario**

---

## 🚀 Instalación y Compilación

1. Clona este repositorio:
   ```bash
   git clone https://github.com/TU-USUARIO/Gestion-Antimicrobianos-2026.git
   ```
2. Abre la solución (`.sln`) en **Visual Studio**.
3. Asegúrate de restaurar los paquetes NuGet necesarios:
   * `System.Data.SQLite`
   * `System.Text.Encoding.CodePages` *(necesario para soportar archivos CSV codificados en Windows-1252)*
4. Compila el proyecto en modo **Debug** o **Release** (`F5` o `Ctrl + Shift + B`).

---

## 📝 Licencia

Este proyecto se distribuye bajo la licencia que definas en tu repositorio (por ejemplo, MIT o uso privado/propietario). Actualiza esta sección según tus necesidades.
