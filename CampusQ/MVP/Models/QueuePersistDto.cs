using System;
using System.Linq;

namespace CampusQ.MVP.Models
{
    public class QueuePersistDto
    {
        public int TicketNumber { get; set; }

        // per-service-per-purpose sequence number (separates Registrar / Cashier numbering by purpose)
        public int ServiceTicketNumber { get; set; }

        // Explicit name parts for clearer mapping to DB rows
        public string FirstName { get; set; } = "";
        public string MiddleName { get; set; } = "";
        public string LastName { get; set; } = "";

        // Backwards-compatible display property. Getter composes from parts;
        // setter parses common formats into the component properties.
        public string Name
        {
            get
            {
                if (string.IsNullOrWhiteSpace(LastName))
                {
                    if (string.IsNullOrWhiteSpace(FirstName)) return "";
                    return string.IsNullOrWhiteSpace(MiddleName) ? FirstName : $"{FirstName} {MiddleName}";
                }

                return string.IsNullOrWhiteSpace(FirstName)
                    ? LastName
                    : string.IsNullOrWhiteSpace(MiddleName)
                        ? $"{LastName}, {FirstName}"
                        : $"{LastName}, {FirstName} {MiddleName}";
            }
            set
            {
                FirstName = MiddleName = LastName = "";

                if (string.IsNullOrWhiteSpace(value)) return;

                var name = value.Trim();

                // Prefer "Last, First Middle"
                if (name.Contains(","))
                {
                    var parts = name.Split(new[] { ',' }, 2);
                    LastName = parts[0].Trim();
                    var rest = parts.Length > 1 ? parts[1].Trim() : "";
                    var tokens = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length > 0) FirstName = tokens[0].Trim();
                    if (tokens.Length > 1) MiddleName = string.Join(" ", tokens.Skip(1));
                }
                else
                {
                    // Fallback: "First Middle Last" or "First Last"
                    var tokens = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length == 1)
                    {
                        FirstName = tokens[0].Trim();
                    }
                    else if (tokens.Length == 2)
                    {
                        FirstName = tokens[0].Trim();
                        LastName = tokens[1].Trim();
                    }
                    else
                    {
                        FirstName = tokens[0].Trim();
                        LastName = tokens[^1].Trim();
                        if (tokens.Length > 2)
                        {
                            MiddleName = string.Join(" ", tokens.Skip(1).Take(tokens.Length - 2));
                        }
                    }
                }
            }
        }

        public int YearLevel { get; set; }
        public string Purpose { get; set; } = "";
        public string Service { get; set; } = "";
        public DateTime TimeAdded { get; set; }

        public string TicketLabel
        {
            get
            {
                var number = ServiceTicketNumber > 0 ? ServiceTicketNumber : TicketNumber;
                var prefix = BuildPrefix(Service, Purpose);
                return $"{prefix}-{number:D3}";
            }
        }

        private static string BuildPrefix(string service, string purpose)
        {
            var s = !string.IsNullOrWhiteSpace(service) ? char.ToUpperInvariant(service.Trim()[0]) : 'O';
            var pChar = GetFirstAlpha(purpose);
            if (pChar == '\0') return s.ToString();
            return $"{s}{pChar}";
        }

        private static char GetFirstAlpha(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return '\0';
            foreach (var ch in text)
            {
                if (char.IsLetter(ch)) return char.ToUpperInvariant(ch);
            }
            return '\0';
        }
    }
}