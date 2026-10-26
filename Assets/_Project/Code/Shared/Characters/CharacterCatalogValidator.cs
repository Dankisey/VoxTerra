using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    public sealed class CharacterCatalogValidator
    {
        private const float WIDTH_TOLERANCE = 0.0001f;
        private const byte NO_PART = 0;
        private const byte NO_RACE = 0;
        private const int MAX_CHOICES = byte.MaxValue + 1;
        private const string CLOTHING_TITLE = "Catalog clothing";

        public bool IsWidthValid(Mesh mesh)
        {
            if (mesh == null)
                return false;

            Vector3 size = mesh.bounds.size;
            float allowedWidth = CharacterCatalogLimits.MAX_PART_WIDTH + WIDTH_TOLERANCE;

            return size.x <= allowedWidth && size.z <= allowedWidth;
        }

        public bool TryValidateParts(IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seenIds = new HashSet<byte>();

            for (int index = 0; index < parts.Count; index++)
                ValidatePart(parts[index], seenIds, errors);

            return errors.Count == countBefore;
        }

        public bool TryValidateRaces(CharacterPartCatalog catalog, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seenIds = new HashSet<byte>();

            if (catalog.Races.Count == 0)
                errors.Add("Catalog: at least one race is required");

            ValidatePalette(CLOTHING_TITLE, catalog.ClothingColors, errors);

            for (int index = 0; index < catalog.Races.Count; index++)
                ValidateRace(catalog.Races[index], catalog.Parts, seenIds, errors);

            return errors.Count == countBefore;
        }

        private void ValidateRace(CharacterRace race, IReadOnlyList<CharacterPart> parts, HashSet<byte> seenIds, List<string> errors)
        {
            if (race == null)
            {
                errors.Add("Catalog: a race reference is empty");

                return;
            }

            string title = "Race " + race.name;

            if (race.Id == NO_RACE)
                errors.Add(title + ": zero is reserved for no race");

            if (seenIds.Add(race.Id) == false)
                errors.Add(title + ": ID " + race.Id + " is already used");

            if (race.Genders.Length == 0)
                errors.Add(title + ": at least one gender is required");

            if (race.Genders.Length > MAX_CHOICES)
                errors.Add(title + ": more than " + MAX_CHOICES + " genders");

            foreach (CharacterGender gender in race.Genders)
            {
                ValidateMainPart(title, gender.HeadPart, CharacterSlot.Head, parts, errors);
                ValidateMainPart(title, gender.TorsoPart, CharacterSlot.Torso, parts, errors);
                ValidateOptions(title + " " + gender.Name, gender.Faces, parts, errors);
                ValidateOptions(title + " " + gender.Name, gender.Features, parts, errors);
            }

            ValidateMainPart(title, race.HandLeftPart, CharacterSlot.HandLeft, parts, errors);
            ValidateMainPart(title, race.HandRightPart, CharacterSlot.HandRight, parts, errors);
            ValidateMainPart(title, race.FootLeftPart, CharacterSlot.FootLeft, parts, errors);
            ValidateMainPart(title, race.FootRightPart, CharacterSlot.FootRight, parts, errors);
            ValidateOptions(title, race.Hairstyles, parts, errors);

            ValidatePalette(title + " skin", race.SkinColors, errors);
            ValidatePalette(title + " hair", race.HairColors, errors);
            ValidatePalette(title + " eyes", race.EyeColors, errors);
        }

        private void ValidateOptions(string title, CharacterRaceOption[] options, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (options.Length > MAX_CHOICES)
                errors.Add(title + ": more than " + MAX_CHOICES + " options in one row");

            foreach (CharacterRaceOption option in options)
            {
                if (option.Part != CharacterRaceOption.NO_PART)
                    ValidateAttachment(title, option.Part, parts, errors);
            }
        }

        private void ValidatePalette(string title, Color[] colors, List<string> errors)
        {
            if (colors.Length == 0)
                errors.Add(title + ": the palette is empty");

            if (colors.Length > MAX_CHOICES)
                errors.Add(title + ": the palette has more than " + MAX_CHOICES + " colors");
        }

        private void ValidatePart(CharacterPart part, HashSet<byte> seenIds, List<string> errors)
        {
            string title = "Part " + part.Name;

            if (part.Id == NO_PART)
                errors.Add(title + ": zero is reserved for no part");

            if (seenIds.Add(part.Id) == false)
                errors.Add(title + ": ID " + part.Id + " is already used");

            bool isWidthLimited = part.Slot != CharacterSlot.Attachment;

            if (part.Mesh == null)
                errors.Add(title + ": mesh is missing");
            else if (isWidthLimited && IsWidthValid(part.Mesh) == false)
                errors.Add(title + ": wider than " + CharacterCatalogLimits.MAX_PART_WIDTH + " m");
        }

        private void ValidateMainPart(
            string title,
            byte id,
            CharacterSlot slot,
            IReadOnlyList<CharacterPart> parts,
            List<string> errors
        )
        {
            if (TryFindPart(parts, id, out CharacterPart part) == false)
            {
                errors.Add(title + ": part with ID " + id + " is missing from the catalog (slot " + slot + ")");

                return;
            }

            if (part.Slot != slot)
                errors.Add(title + ": part " + part.Name + " is in the wrong slot");
        }

        private void ValidateAttachment(string title, byte id, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (TryFindPart(parts, id, out CharacterPart part) == false)
            {
                errors.Add(title + ": attachment with ID " + id + " is missing from the catalog");

                return;
            }

            if (part.Slot != CharacterSlot.Attachment)
                errors.Add(title + ": part " + part.Name + " is not an attachment");
        }

        private bool TryFindPart(IReadOnlyList<CharacterPart> parts, byte id, out CharacterPart found)
        {
            for (int index = 0; index < parts.Count; index++)
            {
                if (parts[index].Id != id)
                    continue;

                found = parts[index];

                return true;
            }

            found = null;

            return false;
        }
    }
}
