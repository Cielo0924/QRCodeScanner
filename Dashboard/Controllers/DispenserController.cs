using Dashboard.Data;
using Dashboard.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System.Diagnostics;
using System.Linq;
using System.Net;

namespace Dashboard.Controllers
{
    public class DispenserController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DispenserController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create()
        {
            var units = _context.Set<Unit>()
                .FromSqlRaw(@"
            SELECT 
                CAST(StationID AS NVARCHAR(10)) AS UnitID,
                Station AS UnitName
            FROM Build_File.dbo.tbCoStation
        ")
                .OrderBy(u => u.UnitName)
                .ToList();

            ViewBag.UnitMap = System.Text.Json.JsonSerializer.Serialize(units);

            return View();
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Dispenser dispenser)
        {
            if (!string.IsNullOrEmpty(dispenser.UnitID))
            {

                if (_context.Dispensers.Any(d => d.DispenserID == dispenser.DispenserID))
                {
                    TempData["Error"] = "Dispenser already exists.";
                    return View(dispenser);  // Show error sa user, huwag mag-save
                }

                // Normalize the UnitID
                var normalizedUnitID = dispenser.UnitID.Trim();

                var units = _context.Set<Unit>()
                    .FromSqlRaw(@"
            SELECT CAST(StationID AS NVARCHAR(10)) AS UnitID,
                   Station AS UnitName
            FROM Build_File.dbo.tbCoStation
        ")
                    .ToList();

                var unitExists = units.Any(u => string.Equals(u.UnitID.Trim(), normalizedUnitID, StringComparison.OrdinalIgnoreCase));
                if (!unitExists)
                {
                    TempData["Error"] = "Invalid Station/Unit.";
                    return View(dispenser);
                }

                dispenser.UnitID = normalizedUnitID; // Ensure trimmed value is saved
            }
            else
            {
                TempData["Error"] = "UnitID is required.";
                return View(dispenser);
            }





            dispenser.IsActive = true;
            dispenser.DateAdded = DateTime.Now;
            dispenser.LastRefill = "Not Checked yet";

            _context.Dispensers.Add(dispenser);
            await _context.SaveChangesAsync();

            string ip = "localhost"; // fallback
            try
            {
                ip = Dns.GetHostEntry(Dns.GetHostName())
                        .AddressList
                        .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                        .ToString() ?? "localhost";
            }
            catch { /* Log if needed */ }

            var port = Request.Host.Port ?? 5000;
            string url = $"https://{ip}:{port}/DispenserLogs/LogForm?dispenserId={dispenser.DispenserID}";

            var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new Base64QRCode(qrCodeData);
            string qrBase64 = qrCode.GetGraphic(20);

            dispenser.QRCodeURL = url;
            dispenser.QRCodeImageBase64 = qrBase64;
            _context.Update(dispenser);
            await _context.SaveChangesAsync();

            HttpContext.Session.SetString("QRCodeImage", qrBase64);
            HttpContext.Session.SetString("GeneratedDispenserID", dispenser.DispenserID);

            TempData["Success"] = "Dispenser created successfully!";
            return RedirectToAction("QRGenerated");
        }

        [HttpGet]
        public IActionResult QRGenerated()
        {
            var qrBase64 = HttpContext.Session.GetString("QRCodeImage");
            var dispenserId = HttpContext.Session.GetString("GeneratedDispenserID");

            if (string.IsNullOrEmpty(qrBase64) || string.IsNullOrEmpty(dispenserId))
            {
                TempData["Error"] = "QR Code generation failed or session expired.";
                return RedirectToAction("Create");
            }

            var units = _context.Set<Unit>()
                .FromSqlRaw(@"
            SELECT 
                CAST(StationID AS NVARCHAR(10)) AS UnitID,
                Station AS UnitName
            FROM Build_File.dbo.tbCoStation
        ")
                .ToList();

            // ✅ Query the dispenser here
            var dispenser = _context.Dispensers
                .FirstOrDefault(d => d.DispenserID == dispenserId);

            if (dispenser == null)
            {
                TempData["Error"] = "Dispenser not found in the database.";
                return RedirectToAction("Create");
            }

            ViewBag.Units = units;
            ViewBag.Dispenser = dispenser;

            return View();
        }


        [HttpGet]
        public IActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return BadRequest();

var dispenser = _context.Dispensers
    .FromSqlRaw(@"
        SELECT d.*, 
               u.UnitID, 
               u.UnitName
        FROM Dispensers d
        LEFT Jvar dispenser = _context.Set<DispenserWithUnitViewModel>()
    .FromSqlRaw(@""
        SELECT d.DispenserID,
               d.Location,
               d.UnitID,
               d.QRCodeImageBase64,
               u.UnitName
        FROM Dispensers d
        LEFT JOIN Units u ON d.UnitID = u.UnitID
        WHERE d.DispenserID = {0}
    "", id)
    .FirstOrDefault();
OIN Units u ON d.UnitID = u.UnitID
        WHERE d.DispenserID = {0}
    ", id)
    .AsEnumerable() // para iwas tracking conflict sa EF
    .FirstOrDefault();



            if (dispenser == null)
                return NotFound();

            // Generate QR URL if missing
            if (string.IsNullOrEmpty(dispenser.QRCodeURL))
            {
                try
                {
                    var ip = Dns.GetHostEntry(Dns.GetHostName())
                                .AddressList
                                .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                                .ToString() ?? "localhost";

                    var port = Request.Host.Port ?? 5000;
                    string url = $"https://{ip}:{port}/DispenserLogs/LogForm?dispenserId={dispenser.DispenserID}";
                    dispenser.QRCodeURL = url;
                    _context.Update(dispenser);
                    _context.SaveChanges();
                }
                catch { /* fallback silently */ }
            }

            return PartialView("_QRModalPartial", dispenser);
        }
    }
}