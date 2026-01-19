using System;

namespace ComptaBlazor.Shared
{
    public class EcritureDto
    {
        public long Id { get; set; }
        public string JournalCode { get; set; } = "BQ";
        public DateOnly? Date { get; set; }
        public string Compte { get; set; } = "";
        public string? NumPiece { get; set; }
        public DateOnly? DatePiece { get; set; }
        public string? Tiers { get; set; }
        public string? Libelle { get; set; }
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
    }

    public class JournalDto
    {
        public string Code { get; set; } = "";
        public string Libelle { get; set; } = "";
        public string Type { get; set; } = "GE";
        public string CompteBanque { get; set; } = "";
        public string Display => $"{Code} - {Libelle}";
    }

    public class CompteDto
    {
        public string Code { get; set; } = "";
        public string Intitule { get; set; } = "";
        public string Type { get; set; } = "G";
        public string Display => $"{Code} - {Intitule}";
    }

    public class TiersDto
    {
        public string Code { get; set; } = "";
        public string Nom { get; set; } = "";
        public string Type { get; set; } = "F";
        public string Display => $"{Code} - {Nom}";
    }

    public class BrouillardHeaderDto
    {
        public long Id { get; set; }
        public string JournalCode { get; set; } = "";
        public string Libelle { get; set; } = "";
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string Display => $"Brouillard N° {Id}";
    }

    public class SocieteDto
    {
        public string Code { get; set; } = "";
        public string Nom { get; set; } = "";
        public string? Password { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string Display => $"{Code} - {Nom}";
    }

    public class UtilisateurDto
    {
        public string Username { get; set; } = "";
        public string? SocieteCode { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class SocieteUserDto
    {
        public string Username { get; set; } = "";
        public DateTime LinkedAt { get; set; }
    }
}
