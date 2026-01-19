using Microsoft.AspNetCore.Mvc;
using ComptaBlazor.Shared;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ComptaBlazor.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ComptaController : ControllerBase
    {
        private readonly IDatabaseService _db;

        public ComptaController(IDatabaseService db)
        {
            _db = db;
        }

        // ===== ECRITURES =====

        [HttpGet("ecritures/{societeCode}/{journalCode}")]
        public async Task<List<EcritureDto>> GetEcritures(string societeCode, string journalCode) 
            => await _db.GetEcritures(societeCode, journalCode);

        [HttpPost("ecritures/{societeCode}")]
        public async Task<long> SaveEcriture(string societeCode, [FromBody] EcritureDto e) 
            => await _db.SaveEcriture(societeCode, e);

        [HttpDelete("ecritures/{id}")]
        public async Task DeleteEcriture(long id) => await _db.DeleteEcriture(id);

        // ===== COMPTES =====

        [HttpGet("comptes/{societeCode}")]
        public async Task<List<CompteDto>> GetComptes(string societeCode) => await _db.GetComptes(societeCode);

        [HttpPost("comptes/{societeCode}")]
        public async Task SaveCompte(string societeCode, [FromBody] CompteDto c) => await _db.SaveCompte(societeCode, c);

        [HttpDelete("comptes/{societeCode}/{code}")]
        public async Task DeleteCompte(string societeCode, string code) => await _db.DeleteCompte(societeCode, code);

        // ===== JOURNAUX =====

        [HttpGet("journaux/{societeCode}")]
        public async Task<List<JournalDto>> GetJournaux(string societeCode) => await _db.GetJournaux(societeCode);

        [HttpPost("journaux/{societeCode}")]
        public async Task SaveJournal(string societeCode, [FromBody] JournalDto j) => await _db.SaveJournal(societeCode, j);

        [HttpDelete("journaux/{societeCode}/{code}")]
        public async Task DeleteJournal(string societeCode, string code) => await _db.DeleteJournal(societeCode, code);

        // ===== TIERS =====

        [HttpGet("tiers/{societeCode}")]
        public async Task<List<TiersDto>> GetTiers(string societeCode) => await _db.GetTiers(societeCode);

        [HttpPost("tiers/{societeCode}")]
        public async Task SaveTiers(string societeCode, [FromBody] TiersDto t) => await _db.SaveTiers(societeCode, t);

        [HttpDelete("tiers/{societeCode}/{code}")]
        public async Task DeleteTiers(string societeCode, string code) => await _db.DeleteTiers(societeCode, code);

        // ===== BROUILLARD =====

        [HttpGet("brouillard/headers/{societeCode}")]
        public async Task<List<BrouillardHeaderDto>> GetBrouillardHeaders(string societeCode, [FromQuery] string journalCode) 
            => await _db.GetBrouillardHeaders(societeCode, journalCode);

        [HttpPost("brouillard/headers/{societeCode}")]
        public async Task<long> CreateBrouillardHeader(string societeCode, [FromQuery] string journalCode, [FromQuery] string libelle, [FromQuery] string createdBy) 
            => await _db.CreateBrouillardHeader(societeCode, journalCode, libelle, createdBy);

        [HttpPut("brouillard/headers/{id}")]
        public async Task UpdateBrouillardHeader(long id, [FromQuery] string libelle) => await _db.UpdateBrouillardHeader(id, libelle);

        [HttpDelete("brouillard/headers/{id}")]
        public async Task DeleteBrouillardHeader(long id) => await _db.DeleteBrouillardHeader(id);

        [HttpGet("brouillard/{headerId}")]
        public async Task<List<EcritureDto>> GetBrouillard(long headerId, [FromQuery] string journalCode) => await _db.GetBrouillard(headerId, journalCode);

        [HttpPost("brouillard/{headerId}")]
        public async Task SaveBrouillard(long headerId, [FromBody] List<EcritureDto> ecritures) => await _db.SaveBrouillard(headerId, ecritures);

        [HttpDelete("brouillard/{headerId}")]
        public async Task ClearBrouillard(long headerId) => await _db.ClearBrouillard(headerId);

        // ===== ADMIN =====

        [HttpPost("reset")]
        public async Task ResetDatabase() => await _db.ResetDatabase();

        [HttpPost("seed/{societeCode}")]
        public async Task SeedCompanyData(string societeCode) => await _db.SeedCompanyData(societeCode);

        // ===== SOCIETES =====

        [HttpGet("societes")]
        public async Task<List<SocieteDto>> GetSocietes() => await _db.GetSocietes();

        [HttpGet("societes/{code}")]
        public async Task<SocieteDto?> GetSociete(string code) => await _db.GetSociete(code);

        [HttpGet("societes/user/{username}")]
        public async Task<List<SocieteDto>> GetSocietesForUser(string username) => await _db.GetSocietesForUser(username);

        [HttpPost("societes")]
        public async Task CreateSociete([FromBody] SocieteDto societe) => await _db.CreateSociete(societe);

        [HttpDelete("societes/{code}")]
        public async Task DeleteSociete(string code) => await _db.DeleteSociete(code);

        [HttpPost("societes/{code}/validate")]
        public async Task<bool> ValidateSocietePassword(string code, [FromBody] PasswordValidationRequest request)
            => await _db.ValidateSocietePassword(code, request.password);

        // ===== UTILISATEURS =====

        [HttpGet("utilisateurs/{username}")]
        public async Task<UtilisateurDto?> GetUtilisateur(string username) => await _db.GetUtilisateur(username);

        [HttpPost("utilisateurs/{username}")]
        public async Task CreateUtilisateur(string username) => await _db.CreateUtilisateur(username);

    [HttpGet("utilisateurs/{username}/access/{societeCode}")]
        public async Task<bool> UserHasAccessToSociete(string username, string societeCode)
            => await _db.UserHasAccessToSociete(username, societeCode);

        [HttpPost("utilisateurs/{username}/access/{societeCode}")]
        public async Task GrantUserAccessToSociete(string username, string societeCode)
            => await _db.GrantUserAccessToSociete(username, societeCode);

        [HttpDelete("utilisateurs/{username}/access/{societeCode}")]
        public async Task RevokeUserAccessToSociete(string username, string societeCode)
            => await _db.RevokeUserAccessToSociete(username, societeCode);

        [HttpGet("societes/{societeCode}/users")]
        public async Task<List<SocieteUserDto>> GetUsersForSociete(string societeCode)
            => await _db.GetUsersForSociete(societeCode);

        [HttpPut("societes")]
        public async Task UpdateSociete([FromBody] SocieteDto societe)
            => await _db.UpdateSociete(societe);

        // ===== DYNAMIC TEXTS (JSON) =====

        [HttpGet("texts/{societeCode}")]
        public async Task<Dictionary<string, string>> GetAllAppTexts(string societeCode) => await _db.GetAllAppTexts(societeCode);

        [HttpPost("texts/{societeCode}")]
        public async Task SaveAppText(string societeCode, [FromQuery] string key, [FromBody] TextValue value) 
            => await _db.SaveAppText(societeCode, key, value.Value);
    }

    public record TextValue(string Value);

    // Helper class for password validation request
    public record PasswordValidationRequest(string? password);
}
