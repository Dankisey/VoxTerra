using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    public sealed class CharacterCatalogValidator
    {
        private const float SIZE_TOLERANCE = 0.0001f;
        private const byte NO_PART = 0;
        private const byte NO_RACE = 0;
        private const int MAX_CHOICES = byte.MaxValue + 1;
        private const string CLOTHING_TITLE = "Catalog clothing";

        private readonly CreatureBone[] _leftFingerBones =
        {
            CreatureBone.LeftThumbProximal, CreatureBone.LeftThumbDistal,
            CreatureBone.LeftIndexProximal, CreatureBone.LeftIndexIntermediate, CreatureBone.LeftIndexDistal,
            CreatureBone.LeftMiddleProximal, CreatureBone.LeftMiddleIntermediate, CreatureBone.LeftMiddleDistal,
            CreatureBone.LeftLittleProximal, CreatureBone.LeftLittleIntermediate, CreatureBone.LeftLittleDistal
        };

        private readonly CreatureBone[] _rightFingerBones =
        {
            CreatureBone.RightThumbProximal, CreatureBone.RightThumbDistal,
            CreatureBone.RightIndexProximal, CreatureBone.RightIndexIntermediate, CreatureBone.RightIndexDistal,
            CreatureBone.RightMiddleProximal, CreatureBone.RightMiddleIntermediate, CreatureBone.RightMiddleDistal,
            CreatureBone.RightLittleProximal, CreatureBone.RightLittleIntermediate, CreatureBone.RightLittleDistal
        };

        public bool IsWidthValid(Mesh mesh)
        {
            return IsSizeValid(mesh, CharacterSlot.Torso);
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

        private bool IsSizeValid(Mesh mesh, CharacterSlot slot)
        {
            if (mesh == null)
                return false;

            Vector3 size = mesh.bounds.size;
            float allowedWidth = CharacterCatalogLimits.MAX_PART_WIDTH + SIZE_TOLERANCE;
            float allowedDepth = slot == CharacterSlot.Head
                ? CharacterCatalogLimits.MAX_HEAD_DEPTH + SIZE_TOLERANCE
                : CharacterCatalogLimits.MAX_PART_DEPTH + SIZE_TOLERANCE;

            return size.x <= allowedWidth && size.z <= allowedDepth;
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
                ValidateOptions(title + " " + gender.Name, gender.Faces, CharacterSlot.Head, parts, errors);
                ValidateOptions(title + " " + gender.Name, gender.Features, CharacterSlot.Attachment, parts, errors);
                ValidateBodyAttachments(title + " " + gender.Name, gender.BodyAttachments, parts, errors);
                ValidateSwaps(title + " " + gender.Name, race, gender, parts, errors);
            }

            ValidateMainPart(title, race.HandLeftPart, CharacterSlot.HandLeft, parts, errors);
            ValidateMainPart(title, race.HandRightPart, CharacterSlot.HandRight, parts, errors);
            ValidateFingers(title, race.HandLeftPart, _leftFingerBones, parts, errors);
            ValidateFingers(title, race.HandRightPart, _rightFingerBones, parts, errors);
            ValidateMainPart(title, race.FootLeftPart, CharacterSlot.FootLeft, parts, errors);
            ValidateMainPart(title, race.FootRightPart, CharacterSlot.FootRight, parts, errors);
            ValidateOptions(title, race.Hairstyles, CharacterSlot.Attachment, parts, errors);
            ValidatePalette(title + " skin", race.SkinColors, errors);
            ValidatePalette(title + " hair", race.HairColors, errors);
            ValidatePalette(title + " eyes", race.EyeColors, errors);
        }

        private void ValidateBodyAttachments(string title, byte[] attachments, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            for (int index = 0; index < attachments.Length; index++)
                ValidateMainPart(title, attachments[index], CharacterSlot.Attachment, parts, errors);

            if (attachments.Length > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add(title + ": too many permanent attachments");
        }

        private void ValidateOptions(string title, CharacterRaceOption[] options, CharacterSlot allowedSlot, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (options.Length > MAX_CHOICES)
                errors.Add(title + ": more than " + MAX_CHOICES + " options in one row");

            foreach (CharacterRaceOption option in options)
            {
                if (option.Part != CharacterRaceOption.NO_PART)
                    ValidateOptionPart(title, option.Part, allowedSlot, parts, errors);
            }
        }

        private void ValidateSwaps(string title, CharacterRace race, CharacterGender gender, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            HashSet<byte> pickableParts = PickablePartsOf(race, gender);

            ValidateRowSwaps(title, race.Hairstyles, pickableParts, parts, errors);
            ValidateRowSwaps(title, gender.Faces, pickableParts, parts, errors);
            ValidateRowSwaps(title, gender.Features, pickableParts, parts, errors);
        }

        private HashSet<byte> PickablePartsOf(CharacterRace race, CharacterGender gender)
        {
            HashSet<byte> found = new HashSet<byte>
            {
                gender.HeadPart, gender.TorsoPart, race.HandLeftPart, race.HandRightPart, race.FootLeftPart, race.FootRightPart
            };

            found.UnionWith(gender.BodyAttachments);
            AddOptionParts(race.Hairstyles, found);
            AddOptionParts(gender.Faces, found);
            AddOptionParts(gender.Features, found);
            found.Remove(NO_PART);

            return found;
        }

        private void AddOptionParts(CharacterRaceOption[] options, HashSet<byte> found)
        {
            foreach (CharacterRaceOption option in options)
                found.Add(option.Part);
        }

        private void ValidateRowSwaps(
            string title,
            CharacterRaceOption[] options,
            HashSet<byte> pickableParts,
            IReadOnlyList<CharacterPart> parts,
            List<string> errors
        )
        {
            foreach (CharacterRaceOption option in options)
            {
                string optionTitle = title + " option " + option.Name;
                HashSet<byte> swappedParts = new HashSet<byte>();

                foreach (CharacterPartSwap swap in option.PartSwaps)
                {
                    ValidateSwap(optionTitle, swap, pickableParts, parts, errors);

                    if (swappedParts.Add(swap.From) == false)
                        errors.Add(optionTitle + ": part ID " + swap.From + " is swapped twice");
                }
            }
        }

        private void ValidateSwap(
            string title,
            CharacterPartSwap swap,
            HashSet<byte> pickableParts,
            IReadOnlyList<CharacterPart> parts,
            List<string> errors
        )
        {
            if (pickableParts.Contains(swap.From) == false)
                errors.Add(title + ": part ID " + swap.From + " is never picked for this gender, so swapping it does nothing");

            if (TryFindPart(parts, swap.To, out CharacterPart to) == false)
            {
                errors.Add(title + ": swap part with ID " + swap.To + " is missing from the catalog");

                return;
            }

            bool fillsAnotherSlot = TryFindPart(parts, swap.From, out CharacterPart from) && from.Slot != to.Slot;

            if (fillsAnotherSlot)
                errors.Add(title + ": part " + to.Name + " does not fill the slot of " + from.Name);
        }

        private void ValidatePalette(string title, ColorRamp[] colors, List<string> errors)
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
            else if (isWidthLimited && IsSizeValid(part.Mesh, part.Slot) == false)
                errors.Add(title + ": exceeds the part width or depth limit");

            ValidatePieces(title, part, errors);
        }

        private void ValidatePieces(string title, CharacterPart part, List<string> errors)
        {
            HashSet<CreatureBone> seenBones = new HashSet<CreatureBone> { part.Bone };

            foreach (CharacterPartPiece piece in part.Pieces)
            {
                if (piece == null)
                {
                    errors.Add(title + ": a piece is empty");

                    continue;
                }

                string pieceTitle = title + " piece " + piece.Name;

                if (piece.Mesh == null)
                    errors.Add(pieceTitle + ": mesh is missing");

                bool isRegularOnUsedBone = piece.IsClaw == false && seenBones.Add(piece.Bone) == false;

                if (piece.Bone == CreatureBone.None)
                    errors.Add(pieceTitle + ": bone is missing");
                else if (isRegularOnUsedBone)
                    errors.Add(pieceTitle + ": bone " + piece.Bone + " is already used by this part");
            }

            ValidateClaws(title, part, errors);
        }

        private void ValidateClaws(string title, CharacterPart part, List<string> errors)
        {
            HashSet<CreatureBone> clawBones = new HashSet<CreatureBone>();

            foreach (CharacterPartPiece piece in part.Pieces)
            {
                bool isClawWithBone = piece != null && piece.IsClaw && piece.Bone != CreatureBone.None;

                if (isClawWithBone == false)
                    continue;

                string pieceTitle = title + " claw " + piece.Name;

                if (HasRegularPieceOn(part, piece.Bone) == false)
                    errors.Add(pieceTitle + ": no regular piece of this part sits on " + piece.Bone);

                if (clawBones.Add(piece.Bone) == false)
                    errors.Add(pieceTitle + ": bone " + piece.Bone + " already has a claw");
            }
        }

        private bool HasRegularPieceOn(CharacterPart part, CreatureBone bone)
        {
            foreach (CharacterPartPiece piece in part.Pieces)
            {
                bool isMatch = piece != null && piece.IsClaw == false && piece.Bone == bone;

                if (isMatch)
                    return true;
            }

            return false;
        }

        private void ValidateFingers(string title, byte handId, CreatureBone[] fingerBones, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (TryFindPart(parts, handId, out CharacterPart hand) == false)
                return;

            foreach (CreatureBone bone in fingerBones)
            {
                if (HasRegularPieceOn(hand, bone) == false)
                    errors.Add(title + ": hand " + hand.Name + " has no piece on " + bone);
            }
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

        private void ValidateOptionPart(string title, byte id, CharacterSlot allowedSlot, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (TryFindPart(parts, id, out CharacterPart part) == false)
            {
                errors.Add(title + ": option part with ID " + id + " is missing from the catalog");

                return;
            }

            bool isAllowed = part.Slot == CharacterSlot.Attachment || part.Slot == allowedSlot;

            if (isAllowed == false)
                errors.Add(title + ": part " + part.Name + " is not allowed in this option row");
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
