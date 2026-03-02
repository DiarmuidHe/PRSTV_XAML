using Microsoft.EntityFrameworkCore;
using PRST_XAML.ViewModels.Pages;
using PRSTV_ClassLibrary.SupabaseTbls;
using PRSTV_ConsoleApp.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PRST_XAML.Services
{
    /// <summary>
    /// Centralizes EditBallot persistence logic so the page view-model stays UI-focused.
    ///
    /// Mirrors Solution-master EditDoubtful behavior:
    /// - ballot state + preferences are saved together (on explicit SAVE)
    /// - preferences are inserted/updated/deleted based on current grid values
    /// </summary>
    public sealed class BallotEditorService
    {
        public async Task SaveBallotAsync(
            long ballotId,
            long randomBallotId,
            BALLOT_STATE newState,
            ObservableCollection<BallotPreferenceEditRowVm> rows)
        {
            if (rows is null) throw new ArgumentNullException(nameof(rows));

            using var db = new RawBallotDbContext();

            // 1) Update ballot state
            var ballot = await db.BallotPapers.FirstAsync(b => b.Id == ballotId);
            ballot.BallotState = newState;

            // 2) Load existing preferences for this ballot (id -> entity)
            var existing = await db.BallotPreferences
                .Where(p => p.RandomBallotId == randomBallotId)
                .ToListAsync();

            var existingById = existing.ToDictionary(p => p.Id);

            // 3) Apply row changes
            var inserts = new List<(BallotPreferenceEditRowVm row, BallotPreferenceEF ent)>();

            foreach (var row in rows)
            {
                if (row.PreferenceId == 0)
                {
                    // No existing row. Only insert if user entered a preference value.
                    if (row.Preference.HasValue)
                    {
                        var ent = new BallotPreferenceEF
                        {
                            CandidateId = row.CandidateId,
                            RandomBallotId = row.RandomBallotId,
                            Preference = row.Preference.Value
                        };
                        db.BallotPreferences.Add(ent);
                        inserts.Add((row, ent));
                    }

                    continue;
                }

                // Existing preference row present in DB.
                if (!existingById.TryGetValue(row.PreferenceId, out var existingEnt))
                {
                    // Stale UI row ID (DB changed externally). Be conservative: treat as insert/update by candidate.
                    // We resolve by looking up candidate+ballot. If found, update; otherwise insert.
                    var byCandidate = existing.FirstOrDefault(p => p.CandidateId == row.CandidateId);
                    if (byCandidate is not null)
                    {
                        if (row.Preference.HasValue)
                        {
                            byCandidate.Preference = row.Preference.Value;
                        }
                        else
                        {
                            db.BallotPreferences.Remove(byCandidate);
                            row.PreferenceId = 0;
                        }
                    }
                    else if (row.Preference.HasValue)
                    {
                        var ent = new BallotPreferenceEF
                        {
                            CandidateId = row.CandidateId,
                            RandomBallotId = row.RandomBallotId,
                            Preference = row.Preference.Value
                        };
                        db.BallotPreferences.Add(ent);
                        inserts.Add((row, ent));
                        row.PreferenceId = 0;
                    }

                    continue;
                }

                if (row.Preference.HasValue)
                {
                    // Update
                    existingEnt.Preference = row.Preference.Value;
                }
                else
                {
                    // Delete
                    db.BallotPreferences.Remove(existingEnt);
                    row.PreferenceId = 0;
                }
            }

            await db.SaveChangesAsync();

            // 4) Reflect inserted IDs back into the UI rows
            foreach (var (row, ent) in inserts)
            {
                row.PreferenceId = ent.Id;
            }
        }
    }
}
