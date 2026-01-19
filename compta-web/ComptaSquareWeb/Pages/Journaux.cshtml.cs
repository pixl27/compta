using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ComptaSquareWeb.Services;

namespace ComptaSquareWeb.Pages
{
    public class JournauxModel : PageModel
    {
        private readonly DatabaseService _db = DatabaseService.Instance;

        public List<JournalDto> Journaux { get; set; } = new();
        public JournalDto? SelectedJournal { get; set; }
        public string? Message { get; set; }
        public bool IsError { get; set; }

        public void OnGet(string? code)
        {
            LoadJournaux();
            if (!string.IsNullOrEmpty(code))
            {
                SelectedJournal = Journaux.FirstOrDefault(j => j.Code == code);
            }
        }

        public IActionResult OnPostSave(string code, string libelle, string type, string? compteBanque)
        {
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(libelle))
            {
                Message = "Le code et le libellé sont obligatoires.";
                IsError = true;
                LoadJournaux();
                return Page();
            }

            var journal = new JournalDto
            {
                Code = code.ToUpper(),
                Libelle = libelle,
                Type = type,
                CompteBanque = compteBanque ?? ""
            };

            _db.SaveJournal(journal);
            Message = "Journal enregistré avec succès !";
            IsError = false;
            LoadJournaux();
            return Page();
        }

        public IActionResult OnPostDelete(string code)
        {
            _db.DeleteJournal(code);
            Message = "Journal supprimé.";
            LoadJournaux();
            return Page();
        }

        private void LoadJournaux()
        {
            Journaux = _db.GetJournaux();
        }
    }
}
