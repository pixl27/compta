using System.Collections.Generic;
using System.Threading.Tasks;

namespace ComptaBlazor.Shared
{
    public interface IDatabaseService
    {
        // Ecritures (filtered by SocieteCode)
        Task<List<EcritureDto>> GetEcritures(string societeCode, string journalCode);
        Task<long> SaveEcriture(string societeCode, EcritureDto e);
        Task DeleteEcriture(long id);

        // Comptes (filtered by SocieteCode)
        Task<List<CompteDto>> GetComptes(string societeCode);
        Task SaveCompte(string societeCode, CompteDto c);
        Task DeleteCompte(string societeCode, string code);

        // Journaux & Tiers (filtered by SocieteCode)
        Task<List<JournalDto>> GetJournaux(string societeCode);
        Task SaveJournal(string societeCode, JournalDto j);
        Task DeleteJournal(string societeCode, string code);
        Task<List<TiersDto>> GetTiers(string societeCode);
        Task SaveTiers(string societeCode, TiersDto t);
        Task DeleteTiers(string societeCode, string code);

        // Brouillard (filtered by SocieteCode)
        Task<List<BrouillardHeaderDto>> GetBrouillardHeaders(string societeCode, string journalCode);
        Task<long> CreateBrouillardHeader(string societeCode, string journalCode, string libelle, string createdBy);
        Task UpdateBrouillardHeader(long id, string libelle);
        Task DeleteBrouillardHeader(long id);
        Task SaveBrouillard(long headerId, List<EcritureDto> ecritures);
        Task<List<EcritureDto>> GetBrouillard(long headerId, string journalCode);
        Task ClearBrouillard(long headerId);

        // Admin
        Task ResetDatabase();

        // Seed data for new company
        Task SeedCompanyData(string societeCode);

        // Societes
        Task<List<SocieteDto>> GetSocietes();
        Task<SocieteDto?> GetSociete(string code);
        Task<List<SocieteDto>> GetSocietesForUser(string username);
        Task CreateSociete(SocieteDto societe);
        Task DeleteSociete(string code);
        Task<bool> ValidateSocietePassword(string code, string? password);

        // Utilisateurs
        Task<UtilisateurDto?> GetUtilisateur(string username);
        Task CreateUtilisateur(string username);
        Task<bool> UserHasAccessToSociete(string username, string societeCode);
        Task GrantUserAccessToSociete(string username, string societeCode);
        Task<List<SocieteUserDto>> GetUsersForSociete(string societeCode);
        Task UpdateSociete(SocieteDto societe);
        Task RevokeUserAccessToSociete(string username, string societeCode);

        // Dynamic Texts (JSON)
        Task<Dictionary<string, string>> GetAllAppTexts(string societeCode);
        Task SaveAppText(string societeCode, string key, string value);
    }
}
