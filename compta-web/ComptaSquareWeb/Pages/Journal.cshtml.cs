using Microsoft.AspNetCore.Mvc.RazorPages;
using ComptaSquareWeb.Services;

namespace ComptaSquareWeb.Pages
{
    public class JournalModel : PageModel
    {
        private readonly DatabaseService _db = DatabaseService.Instance;

        public string? JournalCode { get; set; }
        public List<JournalDto> Journaux { get; set; } = new();
        public List<EcritureDto> Ecritures { get; set; } = new();

        public decimal TotalDebit => Ecritures.Sum(e => e.Debit ?? 0);
        public decimal TotalCredit => Ecritures.Sum(e => e.Credit ?? 0);
        public bool IsBalanced => Math.Abs(TotalDebit - TotalCredit) < 0.01m;

        public void OnGet(string? journal)
        {
            JournalCode = journal;
            Journaux = _db.GetJournaux();

            if (string.IsNullOrEmpty(journal))
            {
                // Charger toutes les écritures
                foreach (var j in Journaux)
                {
                    Ecritures.AddRange(_db.GetEcritures(j.Code));
                }
                Ecritures = Ecritures.OrderBy(e => e.JournalCode).ThenBy(e => e.Id).ToList();
            }
            else
            {
                Ecritures = _db.GetEcritures(journal);
            }
        }
    }
}
