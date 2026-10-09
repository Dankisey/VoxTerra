using Microsoft.CodeAnalysis;

namespace CubePG.ReplicationGenerator
{
    /// <summary>Ошибки компиляции, которыми генератор отказывает реплицировать компонент.</summary>
    /// <remarks>
    /// Отказ — ошибка сборки с путём поля, а не исключение на старте: сломанный компонент не доезжает
    /// даже до запуска редактора. Исключение — CPGR010: компонент ещё не прошёл через Jenny, и ошибкой
    /// здесь не обойтись — Jenny читает уже собранную DLL Shared.
    /// </remarks>
    internal static class ReplicationDiagnostics
    {
        private const string CATEGORY = "CubePG.Replication";

        public static readonly DiagnosticDescriptor UnsupportedType = Error(
            "CPGR001",
            "Тип поля не реплицируется",
            "Поле {0} типа {1} репликатор передать не умеет: годятся числа, bool, перечисления и структуры из них. Убери [Replicated] с компонента или замени тип поля."
        );

        public static readonly DiagnosticDescriptor StructNotPartial = Error(
            "CPGR002",
            "Структуре нужен partial",
            "Структура {1} (поле {0}) держит приватные поля или буфер фиксированного размера: объяви её partial, чтобы генератор положил запись и чтение внутрь неё."
        );

        public static readonly DiagnosticDescriptor UniqueComponent = Error(
            "CPGR003",
            "Единственный компонент не реплицируется",
            "Компонент {0} помечен и [Unique], и [Replicated]: реплицируются только компоненты сущностей."
        );

        public static readonly DiagnosticDescriptor ReadOnlyField = Error(
            "CPGR004",
            "Поле readonly",
            "Поле {0} объявлено readonly: генератор не может прочитать в него значение из пакета."
        );

        public static readonly DiagnosticDescriptor AutoProperty = Error(
            "CPGR005",
            "Автосвойство вместо поля",
            "{0} — автосвойство: замени его полем, репликатор переносит только поля."
        );

        public static readonly DiagnosticDescriptor NotGameComponent = Error(
            "CPGR006",
            "Компонент не из контекста Game",
            "Компонент {0} помечен [Replicated] без [Game]: номер в пакете берётся из GameComponentsLookup."
        );

        public static readonly DiagnosticDescriptor HiddenComponentField = Error(
            "CPGR007",
            "Поле компонента не public",
            "Поле {0} не public: поля компонента генератор пишет и читает снаружи."
        );

        public static readonly DiagnosticDescriptor ForeignStruct = Error(
            "CPGR008",
            "Структура из чужой сборки",
            "Поле {0} типа {1}: у структуры из чужой сборки генератор видит только публичные поля и не может поручиться за раскладку. Годятся типы Unity.Mathematics и структуры проекта."
        );

        public static readonly DiagnosticDescriptor NestedStruct = Error(
            "CPGR009",
            "Вложенная partial-структура",
            "Структура {1} (поле {0}) объявлена внутри другого типа: вынеси её на уровень namespace, чтобы генератор мог дописать её часть."
        );

        public static readonly DiagnosticDescriptor NotInLookupYet = new DiagnosticDescriptor(
            "CPGR010",
            "Компонента ещё нет в GameComponentsLookup",
            "Компонента {0} ещё нет в GameComponentsLookup: кодек появится после Jenny-Gen.bat gen и повторной компиляции.",
            CATEGORY,
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        private static DiagnosticDescriptor Error(string id, string title, string message)
        {
            return new DiagnosticDescriptor(id, title, message, CATEGORY, DiagnosticSeverity.Error, isEnabledByDefault: true);
        }
    }
}
