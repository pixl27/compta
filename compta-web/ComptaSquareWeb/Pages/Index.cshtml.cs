using Microsoft.AspNetCore.Mvc.RazorPages;
using ComptaSquareWeb.Services;

namespace ComptaSquareWeb.Pages
{
    public class IndexModel : PageModel
    {
        public int JournauxCount { get; set; }
        public int EcrituresCount { get; set; }

        public void OnGet()
        {
            var db = DatabaseService.Instance;
            JournauxCount = db.GetJournaux().Count;
            EcrituresCount = db.GetEcritures("BQ").Count;
        }
    }
}
