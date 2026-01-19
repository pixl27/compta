using ComptaBlazor.Shared;
using System.Net.Http.Json;

namespace ComptaBlazor.Client.Services
{
    public class ClientDatabaseService : IDatabaseService
    {
        private readonly HttpClient _http;

        public ClientDatabaseService(HttpClient http)
        {
            _http = http;
        }

        // ===== ECRITURES =====

        public async Task<List<EcritureDto>> GetEcritures(string societeCode, string journalCode)
        {
            return await _http.GetFromJsonAsync<List<EcritureDto>>($"api/compta/ecritures/{societeCode}/{journalCode}") ?? new();
        }

        public async Task<long> SaveEcriture(string societeCode, EcritureDto e)
        {
            var response = await _http.PostAsJsonAsync($"api/compta/ecritures/{societeCode}", e);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<long>();
        }

        public async Task DeleteEcriture(long id)
        {
            await _http.DeleteAsync($"api/compta/ecritures/{id}");
        }

        // ===== COMPTES =====

        public async Task<List<CompteDto>> GetComptes(string societeCode)
        {
            return await _http.GetFromJsonAsync<List<CompteDto>>($"api/compta/comptes/{societeCode}") ?? new();
        }

        public async Task SaveCompte(string societeCode, CompteDto c)
        {
            await _http.PostAsJsonAsync($"api/compta/comptes/{societeCode}", c);
        }

        public async Task DeleteCompte(string societeCode, string code)
        {
             await _http.DeleteAsync($"api/compta/comptes/{societeCode}/{code}");
        }

        // ===== JOURNAUX =====

        public async Task<List<JournalDto>> GetJournaux(string societeCode)
        {
            return await _http.GetFromJsonAsync<List<JournalDto>>($"api/compta/journaux/{societeCode}") ?? new();
        }

        public async Task SaveJournal(string societeCode, JournalDto j)
        {
            await _http.PostAsJsonAsync($"api/compta/journaux/{societeCode}", j);
        }

        public async Task DeleteJournal(string societeCode, string code)
        {
             await _http.DeleteAsync($"api/compta/journaux/{societeCode}/{code}");
        }

        // ===== TIERS =====

        public async Task<List<TiersDto>> GetTiers(string societeCode)
        {
            return await _http.GetFromJsonAsync<List<TiersDto>>($"api/compta/tiers/{societeCode}") ?? new();
        }

        public async Task SaveTiers(string societeCode, TiersDto t)
        {
            await _http.PostAsJsonAsync($"api/compta/tiers/{societeCode}", t);
        }

        public async Task DeleteTiers(string societeCode, string code)
        {
            await _http.DeleteAsync($"api/compta/tiers/{societeCode}/{code}");
        }

        // ===== BROUILLARD =====

        public async Task<List<BrouillardHeaderDto>> GetBrouillardHeaders(string societeCode, string journalCode)
        {
            return await _http.GetFromJsonAsync<List<BrouillardHeaderDto>>($"api/compta/brouillard/headers/{societeCode}?journalCode={journalCode}") ?? new();
        }

        public async Task<long> CreateBrouillardHeader(string societeCode, string journalCode, string libelle, string createdBy)
        {
             var response = await _http.PostAsync($"api/compta/brouillard/headers/{societeCode}?journalCode={journalCode}&libelle={Uri.EscapeDataString(libelle)}&createdBy={Uri.EscapeDataString(createdBy)}", null);
             response.EnsureSuccessStatusCode();
             return await response.Content.ReadFromJsonAsync<long>();
        }

        public async Task UpdateBrouillardHeader(long id, string libelle)
        {
             await _http.PutAsync($"api/compta/brouillard/headers/{id}?libelle={Uri.EscapeDataString(libelle)}", null);
        }

        public async Task DeleteBrouillardHeader(long id)
        {
             await _http.DeleteAsync($"api/compta/brouillard/headers/{id}");
        }

        public async Task<List<EcritureDto>> GetBrouillard(long headerId, string journalCode)
        {
             return await _http.GetFromJsonAsync<List<EcritureDto>>($"api/compta/brouillard/{headerId}?journalCode={journalCode}") ?? new();
        }

        public async Task SaveBrouillard(long headerId, List<EcritureDto> ecritures)
        {
             await _http.PostAsJsonAsync($"api/compta/brouillard/{headerId}", ecritures);
        }

        public async Task ClearBrouillard(long headerId)
        {
             await _http.DeleteAsync($"api/compta/brouillard/{headerId}");
        }

        // ===== ADMIN =====

        public async Task ResetDatabase()
        {
             await _http.PostAsync("api/compta/reset", null);
        }

        public async Task SeedCompanyData(string societeCode)
        {
             await _http.PostAsync($"api/compta/seed/{societeCode}", null);
        }

        // ===== SOCIETES =====

        public async Task<List<SocieteDto>> GetSocietes()
        {
            var response = await _http.GetAsync("api/compta/societes");
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return new List<SocieteDto>();
            if (!response.IsSuccessStatusCode) return new List<SocieteDto>();
            try { return await response.Content.ReadFromJsonAsync<List<SocieteDto>>() ?? new(); }
            catch { return new List<SocieteDto>(); }
        }

        public async Task<SocieteDto?> GetSociete(string code)
        {
            var response = await _http.GetAsync($"api/compta/societes/{code}");
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return null;
            if (!response.IsSuccessStatusCode) return null;
            try
            {
                return await response.Content.ReadFromJsonAsync<SocieteDto>();
            }
            catch (Exception) // Empty body with 200 OK
            {
                return null;
            }
        }

        public async Task<List<SocieteDto>> GetSocietesForUser(string username)
        {
            var response = await _http.GetAsync($"api/compta/societes/user/{username}");
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return new List<SocieteDto>();
            if (!response.IsSuccessStatusCode) return new List<SocieteDto>();
            try { return await response.Content.ReadFromJsonAsync<List<SocieteDto>>() ?? new(); }
            catch { return new List<SocieteDto>(); }
        }

        public async Task CreateSociete(SocieteDto societe)
        {
            await _http.PostAsJsonAsync("api/compta/societes", societe);
        }

        public async Task DeleteSociete(string code)
        {
            await _http.DeleteAsync($"api/compta/societes/{code}");
        }

        public async Task<bool> ValidateSocietePassword(string code, string? password)
        {
            var response = await _http.PostAsJsonAsync($"api/compta/societes/{code}/validate", new { password });
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<bool>();
        }

        // ===== UTILISATEURS =====

        public async Task<UtilisateurDto?> GetUtilisateur(string username)
        {
            var response = await _http.GetAsync($"api/compta/utilisateurs/{username}");
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return null;
            if (!response.IsSuccessStatusCode) return null;
            try
            {
                return await response.Content.ReadFromJsonAsync<UtilisateurDto>();
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task CreateUtilisateur(string username)
        {
            await _http.PostAsync($"api/compta/utilisateurs/{username}", null);
        }

        public async Task<bool> UserHasAccessToSociete(string username, string societeCode)
        {
            var response = await _http.GetAsync($"api/compta/utilisateurs/{username}/access/{societeCode}");
            return response.IsSuccessStatusCode && await response.Content.ReadFromJsonAsync<bool>();
        }

        public async Task GrantUserAccessToSociete(string username, string societeCode)
        {
            await _http.PostAsync($"api/compta/utilisateurs/{username}/access/{societeCode}", null);
        }

        public async Task RevokeUserAccessToSociete(string username, string societeCode)
        {
            await _http.DeleteAsync($"api/compta/utilisateurs/{username}/access/{societeCode}");
        }

        public async Task<List<SocieteUserDto>> GetUsersForSociete(string societeCode)
        {
            return await _http.GetFromJsonAsync<List<SocieteUserDto>>($"api/compta/societes/{societeCode}/users") ?? new();
        }

        public async Task UpdateSociete(SocieteDto societe)
        {
            await _http.PutAsJsonAsync("api/compta/societes", societe);
        }

        // ===== DYNAMIC TEXTS (JSON) =====

        public async Task<Dictionary<string, string>> GetAllAppTexts(string societeCode)
        {
            return await _http.GetFromJsonAsync<Dictionary<string, string>>($"api/compta/texts/{societeCode}") ?? new();
        }

        public async Task SaveAppText(string societeCode, string key, string value)
        {
            await _http.PostAsJsonAsync($"api/compta/texts/{societeCode}?key={Uri.EscapeDataString(key)}", new { Value = value });
        }
    }
}
