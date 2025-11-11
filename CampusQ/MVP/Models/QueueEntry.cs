using System;
using System.Linq;

namespace CampusQ.MVP.Models
{
    /// <summary>
    /// Represents a queue entry used by cashier/staff views and presenters.
    /// </summary>
    public class QueueEntry
    {
        public QueueEntry()
        {
            FirstName = string.Empty;
            MiddleName = string.Empty;
            LastName = string.Empty;
            Name = string.Empty;
            Purpose = string.Empty;
            Service = string.Empty;
            TimeAdded = DateTime.Now;
        }

        // Primary ticket id (global)
        public int TicketNumber { get; set; }

        // Per-service/per-purpose sequence number (if repository sets it)
        public int ServiceTicketNumber { get; set; }

        // Stored name components
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }

        // Backwards-compatible display property. Getter composes from parts;
        // setter parses common formats into the component properties.
        public string Name
        {
            get
            {
                var parts = new[] { FirstName, MiddleName, LastName }
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .ToArray();
                return parts.Length == 0 ? string.Empty : string.Join(" ", parts);
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    FirstName = MiddleName = LastName = string.Empty;
                    return;
                }

                var tokens = value.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length == 1)
                {
                    FirstName = tokens[0];
                    MiddleName = string.Empty;
                    LastName = string.Empty;
                }
                else if (tokens.Length == 2)
                {
                    FirstName = tokens[0];
                    MiddleName = string.Empty;
                    LastName = tokens[1];
                }
                else
                {
                    FirstName = tokens[0];
                    LastName = tokens[^1];
                    MiddleName = string.Join(" ", tokens.Skip(1).Take(tokens.Length - 2));
                }
            }
        }

        public int YearLevel { get; set; }

        public string Purpose { get; set; }

        public string Service { get; set; }

        public DateTime TimeAdded { get; set; }

        public string TicketLabel
        {
            get
            {
                var seq = ServiceTicketNumber > 0 ? ServiceTicketNumber : TicketNumber;
                var prefix = BuildPrefix(Service, Purpose);
                return $"{prefix}-{seq:D3}";
            }
        }

        private static string BuildPrefix(string service, string purpose)
        {
            // Preferred: first alpha of service + first alpha of purpose, uppercase.
            var s = GetFirstAlpha(service);
            var p = GetFirstAlpha(purpose);

            if (s != '\0' && p != '\0')
                return $"{char.ToUpperInvariant(s)}{char.ToUpperInvariant(p)}";

            // fallback: use first two letters of service or purpose
            var svcLetters = string.Concat((service ?? string.Empty).Where(char.IsLetter)).ToUpperInvariant();
            if (svcLetters.Length >= 2) return svcLetters.Substring(0, 2);

            var purLetters = string.Concat((purpose ?? string.Empty).Where(char.IsLetter)).ToUpperInvariant();
            if (purLetters.Length >= 2) return purLetters.Substring(0, 2);

            // last resort
            return "XX";
        }

        private static char GetFirstAlpha(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return '\0';
            foreach (var ch in text)
            {
                if (char.IsLetter(ch)) return ch;
            }
            return '\0';
        }
    }
}