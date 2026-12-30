#nullable enable
using System;
using System.Collections.Generic;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client.Document
{
    /// <summary>Information about the document open in Navisworks.</summary>
    public static class Document
    {
        /// <summary>
        /// Reads information about the active Navisworks document: title, file name, document units, number
        /// of appended models and their file names. The <c>Stamp</c> value identifies the document
        /// state: when it changes, references from a previous run are no longer valid.
        /// </summary>
        /// <param name="session">Navisworks session from Session.Connect.</param>
        /// <returns name="info">Dictionary with Title, FileName, Units, ModelCount, Models and Stamp.</returns>
        public static Dictionary<string, object> Info(NavisSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            DocumentInfoDto dto = session.Client.Call<DocumentInfoDto>(Operations.DocumentInfo);
            var models = new List<string>();
            foreach (ModelInfoDto model in dto.Models)
            {
                models.Add(model.FileName);
            }

            return new Dictionary<string, object>
            {
                { "Title", dto.Title },
                { "FileName", dto.FileName },
                { "Units", dto.Units },
                { "ModelCount", dto.ModelCount },
                { "Models", models },
                { "Stamp", dto.Stamp }
            };
        }
    }
}
