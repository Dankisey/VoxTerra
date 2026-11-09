using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Characters
{
    // An in-memory catalog: a two-gender race with every row kind, and a smaller second race.
    public sealed class TestCharacterCatalog : IDisposable
    {
        public const byte HEAD = 1;
        public const byte TORSO = 2;
        public const byte HAND_LEFT = 3;
        public const byte HAND_RIGHT = 4;
        public const byte FOOT_LEFT = 5;
        public const byte FOOT_RIGHT = 6;
        public const byte FACE = 7;
        public const byte HAIR = 8;
        public const byte LONG_HAIR = 9;
        public const byte SECOND_TORSO = 10;
        public const byte MARKED_TORSO = 12;
        public const byte MARKED_SECOND_TORSO = 13;
        public const byte MARKED_HAND_LEFT = 14;
        public const byte MARKED_LONG_HAIR = 15;
        public const byte FIRST_RACE = 1;
        public const byte SECOND_RACE = 2;

        private readonly List<Object> _objects = new List<Object>();

        public TestCharacterCatalog()
        {
            FirstRace = CreateRace("First");
            FirstRace.ApplyBodyForAuthoring(
                FIRST_RACE,
                "First",
                new[]
                {
                    new CharacterGender("Male", HEAD, TORSO).WithFaces(CalmFace()).WithFeatures(MaleFeatures()),
                    new CharacterGender("Female", HEAD, SECOND_TORSO).WithFaces(CalmFace())
                },
                HAND_LEFT,
                HAND_RIGHT,
                FOOT_LEFT,
                FOOT_RIGHT
            );
            FirstRace.ApplyHairstylesForAuthoring(
                new[] { new CharacterRaceOption("Bald", CharacterRaceOption.NO_PART), new CharacterRaceOption("Short", HAIR), new CharacterRaceOption("Long", LONG_HAIR) }
            );
            FirstRace.ApplyPalettesForAuthoring(ColorsOf(3), ColorsOf(3), ColorsOf(2), ColorsOf(4));

            SecondRace = CreateRace("Second");
            SecondRace.ApplyBodyForAuthoring(
                SECOND_RACE,
                "Second",
                new[] { new CharacterGender("Only", HEAD, TORSO).WithFaces(CalmFace()).WithFeatures(new[] { new CharacterRaceOption("Long hair", LONG_HAIR) }) },
                HAND_LEFT,
                HAND_RIGHT,
                FOOT_LEFT,
                FOOT_RIGHT
            );
            SecondRace.ApplyHairstylesForAuthoring(new[] { new CharacterRaceOption("Short", HAIR) });
            SecondRace.ApplyPalettesForAuthoring(ColorsOf(1), ColorsOf(1), ColorsOf(1), ColorsOf(2));

            Catalog = ScriptableObject.CreateInstance<CharacterPartCatalog>();
            _objects.Add(Catalog);
            Catalog.ApplyForAuthoring(Parts(), new List<CharacterRace> { FirstRace, SecondRace });
        }

        public CharacterPartCatalog Catalog { get; }
        public CharacterRace FirstRace { get; }
        public CharacterRace SecondRace { get; }

        public AppearanceSet FullFirstRaceAppearance => new AppearanceSet(FIRST_RACE)
            .WithGender(1)
            .WithHairstyle(2)
            .WithFace(0)
            .WithSkinColor(2)
            .WithHairColor(1)
            .WithEyeColor(1)
            .WithClothingColor(3);

        public void Dispose()
        {
            foreach (Object item in _objects)
                Object.DestroyImmediate(item);

            _objects.Clear();
        }

        public ColorRamp[] ColorsOf(int count)
        {
            ColorRamp[] colors = new ColorRamp[count];

            for (int index = 0; index < count; index++)
                colors[index] = new ColorRamp(new Color(index * 0.1f, 0.5f, 1f - index * 0.1f));

            return colors;
        }

        public CharacterRaceOption[] CalmFace()
        {
            return new[] { new CharacterRaceOption("Calm", FACE) };
        }

        public CharacterRaceOption[] MaleFeatures()
        {
            return new[] { new CharacterRaceOption("None", CharacterRaceOption.NO_PART), new CharacterRaceOption("Beard", LONG_HAIR) };
        }

        public CharacterRaceOption MarkedFace(params CharacterPartSwap[] swaps)
        {
            return new CharacterRaceOption("Marked", FACE).WithPartSwaps(swaps);
        }

        public CharacterPart PartOf(byte id, CharacterSlot slot)
        {
            return new CharacterPart(id, "Part " + id, slot, CreatureBone.Head, Vector3.zero, Vector3.zero, MeshOf());
        }

        public CharacterPart HandOf(byte id, CharacterSlot slot, CreatureBone firstFinger, CreatureBone lastFinger)
        {
            List<CharacterPartPiece> pieces = new List<CharacterPartPiece>();

            for (CreatureBone bone = firstFinger; bone <= lastFinger; bone++)
                pieces.Add(new CharacterPartPiece(bone.ToString(), bone, Vector3.zero, MeshOf()));

            return PartOf(id, slot).WithPieces(pieces.ToArray());
        }

        private CharacterRace CreateRace(string name)
        {
            CharacterRace race = ScriptableObject.CreateInstance<CharacterRace>();
            race.name = name;
            _objects.Add(race);

            return race;
        }

        private List<CharacterPart> Parts()
        {
            return new List<CharacterPart>
            {
                PartOf(HEAD, CharacterSlot.Head),
                PartOf(TORSO, CharacterSlot.Torso),
                HandOf(HAND_LEFT, CharacterSlot.HandLeft, CreatureBone.LeftThumbProximal, CreatureBone.LeftLittleDistal),
                HandOf(HAND_RIGHT, CharacterSlot.HandRight, CreatureBone.RightThumbProximal, CreatureBone.RightLittleDistal),
                PartOf(FOOT_LEFT, CharacterSlot.FootLeft),
                PartOf(FOOT_RIGHT, CharacterSlot.FootRight),
                PartOf(FACE, CharacterSlot.Attachment),
                PartOf(HAIR, CharacterSlot.Attachment),
                PartOf(LONG_HAIR, CharacterSlot.Attachment),
                PartOf(SECOND_TORSO, CharacterSlot.Torso),
                PartOf(MARKED_TORSO, CharacterSlot.Torso),
                PartOf(MARKED_SECOND_TORSO, CharacterSlot.Torso),
                HandOf(MARKED_HAND_LEFT, CharacterSlot.HandLeft, CreatureBone.LeftThumbProximal, CreatureBone.LeftLittleDistal),
                PartOf(MARKED_LONG_HAIR, CharacterSlot.Attachment)
            };
        }

        private Mesh MeshOf()
        {
            Mesh mesh = new Mesh();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(0.2f, 0.2f, 0.2f));
            _objects.Add(mesh);

            return mesh;
        }
    }
}
