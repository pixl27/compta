using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ComptaSquareWeb.Services;

namespace ComptaSquareWeb.Pages
{
    public class SaisieModel : PageModel
    {
        private readonly DatabaseService _db = DatabaseService.Instance;

        [BindProperty]
        public string JournalCode { get; set; } = "BQ";

        [BindProperty]
        public List<EcritureDto> Ecritures { get; set; } = new();

        public List<JournalDto> Journaux { get; set; } = new();
        public List<CompteDto> Comptes { get; set; } = new();
        public List<TiersDto> Tiers { get; set; } = new();

        public decimal TotalDebit => Ecritures.Sum(e => e.Debit ?? 0);
        public decimal TotalCredit => Ecritures.Sum(e => e.Credit ?? 0);
        public bool IsBalanced => Math.Abs(TotalDebit - TotalCredit) < 0.01m;

        public string? Message { get; set; }
        public bool IsError { get; set; }

        public void OnGet(string? journal)
        {
            if (!string.IsNullOrEmpty(journal)) JournalCode = journal;
            LoadData();
        }

        public IActionResult OnPost()
        {
            LoadData();
            return Page();
        }

        public IActionResult OnPostAddRow()
        {
            LoadData();
            Ecritures.Add(new EcritureDto { JournalCode = JournalCode });
            return Page();
        }

        public IActionResult OnPostSave()
        {
            LoadLists();

            // Vérifier l'équilibre
            var totalDebit = Ecritures.Sum(e => e.Debit ?? 0);
            var totalCredit = Ecritures.Sum(e => e.Credit ?? 0);

            if (Math.Abs(totalDebit - totalCredit) >= 0.01m)
            {
                Message = $"Impossible de sauvegarder : écritures non équilibrées ! (Écart: {Math.Abs(totalDebit - totalCredit):N2} €)";
                IsError = true;
                return Page();
            }

            // Sauvegarder chaque écriture
            foreach (var e in Ecritures)
            {
                if (string.IsNullOrWhiteSpace(e.Date) && string.IsNullOrWhiteSpace(e.Compte)) continue;
                
                e.JournalCode = JournalCode;
                _db.SaveEcriture(e);
            }

            Message = "Écritures enregistrées avec succès !";
            IsError = false;
            
            // Recharger les données
            Ecritures = _db.GetEcritures(JournalCode);
            if (Ecritures.Count == 0 || !string.IsNullOrEmpty(Ecritures.Last().Date))
            {
                Ecritures.Add(new EcritureDto { JournalCode = JournalCode });
            }
            
            return Page();
        }

        public IActionResult OnPostDelete(long id)
        {
            _db.DeleteEcriture(id);
            LoadData();
            Message = "Ligne supprimée.";
            return Page();
        }

        private void LoadData()
        {
            LoadLists();
            Ecritures = _db.GetEcritures(JournalCode);
            if (Ecritures.Count == 0)
            {
                Ecritures.Add(new EcritureDto { JournalCode = JournalCode });
            }
        }

        private void LoadLists()
        {
            Journaux = _db.GetJournaux();
            Comptes = _db.GetComptes();
            Tiers = _db.GetTiers();
        }
    }
}
