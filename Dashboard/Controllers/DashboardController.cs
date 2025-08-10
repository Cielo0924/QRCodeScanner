using Dashboard.Data;
using Dashboard.Document;
using Dashboard.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using QuestPDF.Fluent;

namespace Dashboard.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        private List<Unit> GetAllStations()
        {
            return _context.Set<Unit>()
                .FromSqlRaw(@"
                    SELECT 
                        CAST(StationID AS NVARCHAR(10)) AS UnitID, 
                        Station AS UnitName 
                    FROM Build_File.dbo.tbCoStation 
                    ORDER BY Station ASC
                ")
                .ToList();
        }

        public IActionResult GenerateQRCodePDF(string id)
        {
            var dispenser = _context.Dispensers
                .FromSqlRaw(@"
                    SELECT *
                    FROM Dispensers
                    WHERE DispenserID = {0}
                ", id)
                .FirstOrDefault();

            if (dispenser == null)
                return NotFound();

            var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(dispenser.QRCodeURL, QRCodeGenerator.ECCLevel.Q);
            var pngQrCode = new PngByteQRCode(qrCodeData);
            byte[] qrImage = pngQrCode.GetGraphic(20);

            var doc = new QRDispenserDocument(
                dispenser.DispenserID,
                dispenser.Location,
                dispenser.UnitID ?? "N/A",
                dispenser.QRCodeImageBase64
            );

            var stream = new MemoryStream();
            doc.GeneratePdf(stream);
            stream.Position = 0;

            return File(stream, "application/pdf", $"QR_{dispenser.DispenserID}.pdf");
        }

        public IActionResult Index(string? unitId, int unitPage = 1)
        {
            int pageSize = 10;

            var allUnits = GetAllStations();

            var dispensersQuery = _context.Dispensers
                .FromSqlRaw("SELECT * FROM Dispensers")
                .AsQueryable();

            if (!string.IsNullOrEmpty(unitId))
            {
                dispensersQuery = _context.Dispensers
                    .FromSqlRaw(@"
                        SELECT *
                        FROM Dispensers
                        WHERE UnitID = {0}
                    ", unitId);
                ViewBag.FilteredUnitID = unitId;
                ViewBag.FilteredUnitName = allUnits.FirstOrDefault(u => u.UnitID == unitId)?.UnitName;
            }

            var pagedUnits = allUnits.Skip((unitPage - 1) * pageSize).Take(pageSize).ToList();
            int totalPages = (int)Math.Ceiling(allUnits.Count / (double)pageSize);

            var totalDispensers = _context.Dispensers
                .FromSqlRaw("SELECT * FROM Dispensers")
                .Count();

            var totalLogs = _context.DispenserLogs
                .FromSqlRaw("SELECT * FROM DispenserLogs")
                .Count();

            var totalRefills = _context.DispenserLogs
                .FromSqlRaw("SELECT * FROM DispenserLogs WHERE ActionTaken = 'Refill'")
                .Count();

            var totalChecks = _context.DispenserLogs
                .FromSqlRaw("SELECT * FROM DispenserLogs WHERE ActionTaken = 'Check'")
                .Count();

            var totalReplacements = _context.DispenserLogs
                .FromSqlRaw("SELECT * FROM DispenserLogs WHERE ActionTaken = 'Replace'")
                .Count();

            var recentLogs = _context.DispenserLogs
                .FromSqlRaw("SELECT TOP 10 * FROM DispenserLogs ORDER BY DateTime DESC")
                .ToList();

            var viewModel = new DashboardViewModel
            {
                TotalDispensers = totalDispensers,
                TotalLogs = totalLogs,
                TotalRefills = totalRefills,
                TotalChecks = totalChecks,
                TotalReplacements = totalReplacements,
                RecentLogs = recentLogs,
                Dispensers = dispensersQuery.ToList(),
                Units = pagedUnits
            };

            ViewBag.CurrentPage = unitPage;
            ViewBag.TotalPages = totalPages;

            return View(viewModel);
        }

        public IActionResult DispensersList(string unitId)
        {
            var allUnits = GetAllStations();
            var unit = allUnits.FirstOrDefault(u => u.UnitID == unitId);

            var dispensers = _context.Dispensers
                .FromSqlRaw(@"
                    SELECT *
                    FROM Dispensers
                    WHERE UnitID = {0}
                ", unitId)
                .ToList();

            var viewModel = new DashboardViewModel
            {
                Dispensers = dispensers,
                Units = allUnits
            };

            ViewBag.FilteredUnitName = unit?.UnitName;
            ViewBag.FilteredUnitID = unit?.UnitID;

            return View(viewModel);
        }

        public IActionResult GetDispenserLogs()
        {
            var dispenserLogs = _context.Dispensers
                .FromSqlRaw("SELECT * FROM Dispensers")
                .ToList();

            return PartialView("_DispenserLogsPartial", dispenserLogs);
        }
    }
}
