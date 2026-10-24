using System.Collections.Generic;
using _Project.Code.Editor.Combat;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Infrastructure
{
    [TestFixture]
    public sealed class CombatAuthoringTests
    {
        private const string ROOT = "Assets/_Project/CombatAuthoringTestTemp";
        private const string REGISTRY_PATH = ROOT + "/Registry.asset";
        private const ushort FIRST_ID = 1;
        private const ushort SECOND_ID = 2;
        private const ushort THIRD_ID = 3;
        private const ushort IMPORTED_ID = 17;
        private const float ORIGINAL_VALUE = 100f;
        private const float EDITED_VALUE = 137f;
        private const int STATUS_TICKS = 30;
        private const int PERIOD_TICKS = 1;
        private const float NEUTRAL_MULTIPLIER = 1f;
        private const string FIRST_GUID = "11111111111111111111111111111111";
        private const string SECOND_GUID = "22222222222222222222222222222222";

        private readonly List<Object> _transientObjects = new List<Object>();
        private readonly List<string> _errors = new List<string>();
        private CombatIdRegistry _registry;
        private CombatDefinitionAssets _assets;
        private CombatIdAssigner _assigner;
        private bool _ownsFolder;
        private int _undoGroup;

        [SetUp]
        public void SetUp()
        {
            Assert.That(AssetDatabase.IsValidFolder(ROOT), Is.False, "Temporary test folder already exists; it will not be overwritten.");
            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();
            AssetDatabase.CreateFolder("Assets/_Project", "CombatAuthoringTestTemp");
            _ownsFolder = true;
            _registry = Save(ScriptableObject.CreateInstance<CombatIdRegistry>(), "Registry");
            _assets = new CombatDefinitionAssets(ROOT);
            _assigner = new CombatIdAssigner(_registry, _assets);
            _errors.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (_ownsFolder)
            {
                Undo.RevertAllDownToGroup(_undoGroup);
                AssetDatabase.DeleteAsset(ROOT);
                _ownsFolder = false;
            }

            foreach (Object item in _transientObjects)
            {
                if (item != null)
                    Object.DestroyImmediate(item);
            }

            _transientObjects.Clear();
        }

        [Test]
        public void Registry_ZeroIdIsNeverIssued()
        {
            Assert.That(_registry.TryReserve(CombatIdSpace.Stat, 0, FIRST_GUID, out string error), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(_registry.Reservations, Is.Empty);
        }

        [Test]
        public void Registry_EmptyGuidCannotOwnAnId()
        {
            Assert.That(_registry.TryReserve(CombatIdSpace.Stat, FIRST_ID, string.Empty, out string error), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(_registry.Reservations, Is.Empty);
        }

        [Test]
        public void Registry_ReservingTheSameOwnerAndNumberIsIdempotent()
        {
            Reserve(CombatIdSpace.Stat, FIRST_ID, FIRST_GUID);
            Reserve(CombatIdSpace.Stat, FIRST_ID, FIRST_GUID);

            Assert.That(_registry.Reservations.Count, Is.EqualTo(1));
            Assert.That(_registry.TryFindAsset(FIRST_GUID, out CombatIdRegistry.Reservation reservation), Is.True);
            Assert.That(reservation.Space, Is.EqualTo(CombatIdSpace.Stat));
            Assert.That(reservation.Id, Is.EqualTo(FIRST_ID));
        }

        [Test]
        public void Registry_AnOwnerCannotMoveToAnotherNumberOrSpace()
        {
            Reserve(CombatIdSpace.Stat, FIRST_ID, FIRST_GUID);

            Assert.That(_registry.TryReserve(CombatIdSpace.Stat, SECOND_ID, FIRST_GUID, out _), Is.False);
            Assert.That(_registry.TryReserve(CombatIdSpace.Status, FIRST_ID, FIRST_GUID, out _), Is.False);
            Assert.That(_registry.Reservations.Count, Is.EqualTo(1));
        }

        [Test]
        public void Registry_AnIssuedNumberCannotBeGivenToAnotherGuid()
        {
            Reserve(CombatIdSpace.Stat, FIRST_ID, FIRST_GUID);

            Assert.That(_registry.TryReserve(CombatIdSpace.Stat, FIRST_ID, SECOND_GUID, out string error), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(_registry.TryFindAsset(SECOND_GUID, out _), Is.False);
        }

        [Test]
        public void Registry_FreeNumbersAreCalculatedSeparatelyForEachSpace()
        {
            Reserve(CombatIdSpace.Stat, FIRST_ID, FIRST_GUID);
            Reserve(CombatIdSpace.Status, FIRST_ID, SECOND_GUID);

            Assert.That(_registry.TryFindFree(CombatIdSpace.Stat, out ushort statId), Is.True);
            Assert.That(statId, Is.EqualTo(SECOND_ID));
            Assert.That(_registry.TryFindFree(CombatIdSpace.DamageType, out ushort damageId), Is.True);
            Assert.That(damageId, Is.EqualTo(FIRST_ID));
        }

        [Test]
        public void Assigner_AZeroIdReceivesAPersistedReservationAndNumber()
        {
            DamageTypeDefinition definition = Save(DamageTypeDefinition.Create(0), "NewDamage");
            string path = AssetDatabase.GetAssetPath(definition);
            string guid = AssetDatabase.AssetPathToGUID(path);

            AssertAssigned(definition, FIRST_ID);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(REGISTRY_PATH, ImportAssetOptions.ForceUpdate);

            Assert.That(AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(path).Id, Is.EqualTo(FIRST_ID));
            CombatIdRegistry reloaded = AssetDatabase.LoadAssetAtPath<CombatIdRegistry>(REGISTRY_PATH);
            Assert.That(reloaded.TryFindAsset(guid, out CombatIdRegistry.Reservation reservation), Is.True);
            Assert.That(reservation.Id, Is.EqualTo(FIRST_ID));
        }

        [Test]
        public void Assigner_AnImportedNumberIsRegisteredAndKeptOnRepeatedAssignment()
        {
            DamageTypeDefinition definition = Save(DamageTypeDefinition.Create(IMPORTED_ID), "ImportedDamage");

            AssertAssigned(definition, IMPORTED_ID);
            AssertAssigned(definition, IMPORTED_ID);

            Assert.That(_registry.Reservations.Count, Is.EqualTo(1));
        }

        [Test]
        public void Assigner_ACopyRecoversItsOwnNumberAfterUndoRestoresTheSourceNumber()
        {
            DamageTypeDefinition original = Save(DamageTypeDefinition.Create(FIRST_ID), "Original");
            AssertAssigned(original, FIRST_ID);
            string copyPath = ROOT + "/Copy.asset";
            Assert.That(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), copyPath), Is.True);
            DamageTypeDefinition copy = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(copyPath);

            AssertAssigned(copy, SECOND_ID);

            Assert.That(original.Id, Is.EqualTo(FIRST_ID));
            Assert.That(_registry.Reservations.Count, Is.EqualTo(2));
            Undo.FlushUndoRecordObjects();

            Undo.RevertAllDownToGroup(_undoGroup);

            Assert.That(copy.Id, Is.EqualTo(FIRST_ID));
            AssertAssigned(copy, SECOND_ID);

            Assert.That(original.Id, Is.EqualTo(FIRST_ID));
            Assert.That(_registry.Reservations.Count, Is.EqualTo(2));
        }

        [Test]
        public void Assigner_TwoUndoneCopiesCanRecoverTheirOwnReservations()
        {
            const int RESERVATIONS_AFTER_TWO_COPIES = 3;
            DamageTypeDefinition original = Save(DamageTypeDefinition.Create(FIRST_ID), "Original");
            AssertAssigned(original, FIRST_ID);
            string originalPath = AssetDatabase.GetAssetPath(original);
            string firstCopyPath = ROOT + "/FirstCopy.asset";
            string secondCopyPath = ROOT + "/SecondCopy.asset";
            Assert.That(AssetDatabase.CopyAsset(originalPath, firstCopyPath), Is.True);
            Assert.That(AssetDatabase.CopyAsset(originalPath, secondCopyPath), Is.True);
            DamageTypeDefinition firstCopy = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(firstCopyPath);
            DamageTypeDefinition secondCopy = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(secondCopyPath);
            Undo.IncrementCurrentGroup();
            int copiesUndoGroup = Undo.GetCurrentGroup();

            AssertAssigned(firstCopy, SECOND_ID);
            AssertAssigned(secondCopy, THIRD_ID);
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(copiesUndoGroup);

            Assert.That(firstCopy.Id, Is.EqualTo(FIRST_ID));
            Assert.That(secondCopy.Id, Is.EqualTo(FIRST_ID));
            Assert.That(_registry.Reservations.Count, Is.EqualTo(RESERVATIONS_AFTER_TWO_COPIES));

            bool restoredFirst = _assigner.TryAssign(firstCopy, out ushort firstId, out string firstError);
            bool restoredSecond = _assigner.TryAssign(secondCopy, out ushort secondId, out string secondError);

            Assert.That(new[] { restoredFirst, restoredSecond }, Is.All.True, firstError + "\n" + secondError);
            Assert.That(firstId, Is.EqualTo(SECOND_ID));
            Assert.That(secondId, Is.EqualTo(THIRD_ID));
            Assert.That(firstCopy.Id, Is.EqualTo(SECOND_ID));
            Assert.That(secondCopy.Id, Is.EqualTo(THIRD_ID));
            Assert.That(original.Id, Is.EqualTo(FIRST_ID));
            Assert.That(_registry.Reservations.Count, Is.EqualTo(RESERVATIONS_AFTER_TWO_COPIES));
        }

        [Test]
        public void Assigner_DraftsOutsideAnyCatalogReserveTheirNumbers()
        {
            AssetDatabase.CreateFolder(ROOT, "Drafts");
            DamageTypeDefinition draft = DamageTypeDefinition.Create(FIRST_ID);
            AssetDatabase.CreateAsset(draft, ROOT + "/Drafts/Draft.asset");
            DamageTypeDefinition definition = Save(DamageTypeDefinition.Create(0), "NewDamage");

            Assert.That(_assets.ReadAll(), Does.Contain(draft));
            AssertAssigned(definition, SECOND_ID);

            string draftGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(draft));
            Assert.That(_registry.TryFindAsset(draftGuid, out _), Is.True);
        }

        [Test]
        public void Assigner_DeletingAnAssetDoesNotReleaseItsNumber()
        {
            DamageTypeDefinition original = Save(DamageTypeDefinition.Create(FIRST_ID), "Original");
            AssertAssigned(original, FIRST_ID);
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(original));
            Assert.That(AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(original)), Is.True);
            DamageTypeDefinition replacement = Save(DamageTypeDefinition.Create(0), "Replacement");

            AssertAssigned(replacement, SECOND_ID);

            Assert.That(_registry.TryFindAsset(guid, out CombatIdRegistry.Reservation reservation), Is.True);
            Assert.That(reservation.Id, Is.EqualTo(FIRST_ID));
        }

        [Test]
        public void Assigner_EditingARegisteredNumberRestoresItsReservationWithoutIssuingAnotherId()
        {
            DamageTypeDefinition definition = Save(DamageTypeDefinition.Create(FIRST_ID), "Registered");
            AssertAssigned(definition, FIRST_ID);
            SetInt(definition, "_id", SECOND_ID);

            AssertAssigned(definition, FIRST_ID);
            Assert.That(_registry.Reservations.Count, Is.EqualTo(1));
            Assert.That(_registry.Reservations[0].Id, Is.EqualTo(FIRST_ID));
        }

        [Test]
        public void Assigner_AbilitiesAndOrdinaryActionsShareTheirNumbers()
        {
            AbilityDefinition ability = Save(ScriptableObject.CreateInstance<AbilityDefinition>(), "Ability");
            CombatActionDefinition action = Save(CombatActionDefinition.Create(0), "Action");

            AssertAssigned(ability, FIRST_ID);
            AssertAssigned(action, SECOND_ID);

            Assert.That(CombatDefinitionAssets.SpaceOf(ability), Is.EqualTo(CombatIdSpace.Action));
            Assert.That(CombatDefinitionAssets.SpaceOf(action), Is.EqualTo(CombatIdSpace.Action));
        }

        [Test]
        public void Assigner_MeleeWeaponsAndBowsShareTheirNumbers()
        {
            MeleeWeaponDefinition melee = Save(MeleeWeaponDefinition.Create(0), "Melee");
            BowWeaponDefinition bow = Save(BowWeaponDefinition.Create(0, null), "Bow");

            AssertAssigned(melee, FIRST_ID);
            AssertAssigned(bow, SECOND_ID);

            Assert.That(CombatDefinitionAssets.SpaceOf(melee), Is.EqualTo(CombatIdSpace.Weapon));
            Assert.That(CombatDefinitionAssets.SpaceOf(bow), Is.EqualTo(CombatIdSpace.Weapon));
        }

        [Test]
        public void Assigner_UnsavedDefinitionsDoNotConsumeNumbers()
        {
            DamageTypeDefinition definition = DamageTypeDefinition.Create(0);
            _transientObjects.Add(definition);

            Assert.That(_assigner.TryAssign(definition, out ushort id, out string error), Is.False);
            Assert.That(id, Is.Zero);
            Assert.That(error, Is.Not.Empty);
            Assert.That(_registry.Reservations, Is.Empty);
        }

        [Test]
        public void Assigner_UndoingTheAssignedNumberDoesNotUndoTheReservation()
        {
            DamageTypeDefinition definition = Save(DamageTypeDefinition.Create(0), "NewDamage");
            AssertAssigned(definition, FIRST_ID);
            Undo.FlushUndoRecordObjects();

            Undo.RevertAllDownToGroup(_undoGroup);

            Assert.That(definition.Id, Is.Zero);
            Assert.That(_registry.IsReserved(CombatIdSpace.DamageType, FIRST_ID), Is.True);
            AssetDatabase.ImportAsset(REGISTRY_PATH, ImportAssetOptions.ForceUpdate);
            Assert.That(AssetDatabase.LoadAssetAtPath<CombatIdRegistry>(REGISTRY_PATH).IsReserved(CombatIdSpace.DamageType, FIRST_ID), Is.True);

            AssertAssigned(definition, FIRST_ID);

            Assert.That(_registry.Reservations.Count, Is.EqualTo(1));
        }

        [Test]
        public void Validator_AcceptsSavedRegisteredDefinitionsAndTheirExactReferences()
        {
            CombatCatalog catalog = CreateCatalog(out _, out _);

            Assert.That(Validate(catalog), Is.True, JoinErrors());
            Assert.That(_errors, Is.Empty);
        }

        [Test]
        public void Validator_RejectsTwoDefinitionsWithTheSameId()
        {
            CombatCatalog catalog = CreateCatalog(out StatDefinition stat, out StatusDefinition status);
            StatDefinition duplicate = Save(StatDefinition.Create(FIRST_ID, CombatStatKind.None, ORIGINAL_VALUE), "Duplicate");
            catalog.ApplyDefinitionsForAuthoring(Data(new[] { stat, duplicate }, new[] { status }));

            Assert.That(Validate(catalog), Is.False);
            Assert.That(JoinErrors(), Does.Contain("ID is already used"));
        }

        [Test]
        public void Validator_RejectsAnUnregisteredDefinition()
        {
            CombatCatalog catalog = CreateCatalog(out StatDefinition stat, out StatusDefinition status);
            StatDefinition unregistered = Save(StatDefinition.Create(SECOND_ID, CombatStatKind.None, ORIGINAL_VALUE), "Unregistered");
            catalog.ApplyDefinitionsForAuthoring(Data(new[] { stat, unregistered }, new[] { status }));

            Assert.That(Validate(catalog), Is.False);
            Assert.That(JoinErrors(), Does.Contain("Unregistered.asset"));
            Assert.That(JoinErrors(), Does.Contain("reservation"));
        }

        [Test]
        public void Validator_RejectsAnUnsavedDefinitionEvenWhenRuntimeDataIsValid()
        {
            CombatCatalog catalog = CreateCatalog(out _, out _);
            StatDefinition transient = StatDefinition.Create(FIRST_ID, CombatStatKind.Health, ORIGINAL_VALUE);
            _transientObjects.Add(transient);
            catalog.ApplyDefinitionsForAuthoring(Data(new[] { transient }, null));

            AssertRuntimeValid(catalog);

            Assert.That(Validate(catalog), Is.False);
            Assert.That(JoinErrors(), Does.Contain("saved standalone asset"));
        }

        [Test]
        public void Validator_RejectsASavedReferenceWithTheRightIdButADifferentInstance()
        {
            CombatCatalog catalog = CreateCatalog(out _, out StatusDefinition status);
            StatDefinition alias = Save(StatDefinition.Create(FIRST_ID, CombatStatKind.Health, ORIGINAL_VALUE), "Alias");
            status.WithLastingEffects(new ModifyStatLastingEffectData(alias, 0, NEUTRAL_MULTIPLIER));

            AssertRuntimeInvalid(catalog);

            Assert.That(Validate(catalog), Is.False);
            Assert.That(JoinErrors(), Does.Contain("Alias"));
            Assert.That(JoinErrors(), Does.Contain("not included in the catalog"));
        }

        [Test]
        public void Validator_ExaminesReferencesInsideTheCatalogHealthSettings()
        {
            CombatCatalog catalog = CreateCatalog(out StatDefinition stat, out StatusDefinition status);
            StatusDefinition alias = Save(CreateStatus(FIRST_ID, stat), "AliasStatus");
            HealthDefinition health = new HealthDefinition().WithSpawnProtectionStatus(alias);
            catalog.ApplyDefinitionsForAuthoring(Data(new[] { stat }, new[] { status }, health));

            AssertRuntimeInvalid(catalog);

            Assert.That(Validate(catalog), Is.False);
            Assert.That(JoinErrors(), Does.Contain("AliasStatus"));
            Assert.That(JoinErrors(), Does.Contain("not included in the catalog"));
        }

        [Test]
        public void Validator_PreservesManualBalanceEditsAcrossSaveAndReimportAndChangesTheHash()
        {
            CombatCatalog catalog = CreateCatalog(out StatDefinition stat, out _);
            ulong before = CombatContentHash.Compute(catalog.Definitions, catalog.Aim);
            string path = AssetDatabase.GetAssetPath(stat);
            string catalogPath = AssetDatabase.GetAssetPath(catalog);

            using (SerializedObject serialized = new SerializedObject(stat))
            {
                serialized.FindProperty("_baseValue").floatValue = EDITED_VALUE;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssetIfDirty(stat);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(catalogPath, ImportAssetOptions.ForceUpdate);
            CombatCatalog reloaded = AssetDatabase.LoadAssetAtPath<CombatCatalog>(catalogPath);

            Assert.That(Validate(reloaded), Is.True, JoinErrors());
            Assert.That(reloaded.Definitions.StatByKind(CombatStatKind.Health).BaseValue, Is.EqualTo(EDITED_VALUE));
            Assert.That(CombatContentHash.Compute(reloaded.Definitions, reloaded.Aim), Is.Not.EqualTo(before));
            Assert.That(EditorUtility.IsDirty(reloaded), Is.False);
            Assert.That(EditorUtility.IsDirty(reloaded.Definitions.StatByKind(CombatStatKind.Health)), Is.False);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Assert.That(AssetDatabase.LoadAssetAtPath<StatDefinition>(path).BaseValue, Is.EqualTo(EDITED_VALUE));
        }

        [Test]
        public void Validator_RejectsAChangedRegisteredIdEvenWithoutDuplicateNumbers()
        {
            CombatCatalog catalog = CreateCatalog(out StatDefinition stat, out _);
            SetInt(stat, "_id", SECOND_ID);

            AssertRuntimeValid(catalog);

            Assert.That(Validate(catalog), Is.False);
            Assert.That(JoinErrors(), Does.Contain("ID does not match its reservation"));
        }

        [Test]
        public void Validator_ARegistryIsRequiredForSavedDefinitions()
        {
            CombatCatalog catalog = CreateCatalog(out _, out _);
            CombatCatalogAuthoringValidator validator = new CombatCatalogAuthoringValidator(null);

            Assert.That(validator.TryValidate(catalog, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("Combat ID Registry is missing"));
        }

        private T Save<T>(T asset, string name) where T : ScriptableObject
        {
            asset.name = name;
            AssetDatabase.CreateAsset(asset, ROOT + "/" + name + ".asset");

            return asset;
        }

        private void Reserve(CombatIdSpace space, ushort id, string guid)
        {
            Assert.That(_registry.TryReserve(space, id, guid, out string error), Is.True, error);
        }

        private void Register(CombatDefinition definition)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(definition));
            Reserve(CombatDefinitionAssets.SpaceOf(definition), definition.Id, guid);
            EditorUtility.SetDirty(_registry);
            AssetDatabase.SaveAssetIfDirty(_registry);
        }

        private void AssertAssigned(CombatDefinition definition, ushort expected)
        {
            Assert.That(_assigner.TryAssign(definition, out ushort id, out string error), Is.True, error);
            Assert.That(id, Is.EqualTo(expected));
            Assert.That(definition.Id, Is.EqualTo(expected));
        }

        private CombatCatalog CreateCatalog(out StatDefinition stat, out StatusDefinition status)
        {
            stat = Save(StatDefinition.Create(FIRST_ID, CombatStatKind.Health, ORIGINAL_VALUE), "Health");
            status = Save(CreateStatus(FIRST_ID, stat), "HealthStatus");
            Register(stat);
            Register(status);
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            catalog.ApplyDefinitionsForAuthoring(Data(new[] { stat }, new[] { status }));

            return Save(catalog, "Catalog");
        }

        private StatusDefinition CreateStatus(ushort id, StatDefinition stat)
        {
            return StatusDefinition.Create(id, STATUS_TICKS, PERIOD_TICKS)
                .WithLastingEffects(new ModifyStatLastingEffectData(stat, 0, NEUTRAL_MULTIPLIER));
        }

        private CombatCatalogData Data(IEnumerable<StatDefinition> stats, IEnumerable<StatusDefinition> statuses, HealthDefinition health = null)
        {
            return new CombatCatalogData(null, statuses, stats, null, null, null, health: health);
        }

        private bool Validate(CombatCatalog catalog)
        {
            return new CombatCatalogAuthoringValidator(_registry).TryValidate(catalog, _errors);
        }

        private void AssertRuntimeValid(CombatCatalog catalog)
        {
            List<string> errors = new List<string>();
            Assert.That(CombatCatalogValidator.TryValidate(catalog.Definitions, catalog.Aim, errors), Is.True, string.Join("\n", errors));
        }

        private void AssertRuntimeInvalid(CombatCatalog catalog)
        {
            List<string> errors = new List<string>();
            Assert.That(CombatCatalogValidator.TryValidate(catalog.Definitions, catalog.Aim, errors), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain("a different instance outside the catalog"));
        }

        private string JoinErrors()
        {
            return string.Join("\n", _errors);
        }

        private void SetInt(Object asset, string property, int value)
        {
            using (SerializedObject serialized = new SerializedObject(asset))
            {
                serialized.FindProperty(property).intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
