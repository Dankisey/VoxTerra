using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Один персонаж на экране: арматура, мост, собранные по внешности части и постановка стоп.
    /// </summary>
    /// <remarks>
    /// Реестр (<see cref="CharacterViewRegistry"/>) создаёт и убирает эти объекты, шагатель
    /// (<see cref="CharacterRigDriver"/>) правит по ним кости. Разделены они затем, что
    /// у сборки внешности и у постановки стоп разный порядок в кадре: кости надо тронуть
    /// после аниматора, а торс подтянуть уже после костей.
    ///
    /// Масштаб и внешность пересчитываются каждый кадр, а не один раз при появлении: и то,
    /// и другое приезжает от сервера синхронизируемым полем, и в момент спавна у клиента
    /// их ещё может не быть. Сравнение с прошлым значением делает обе проверки почти
    /// бесплатными, а пересборка при смене внешности достаётся тем же кодом даром.
    /// </remarks>
    public sealed class CharacterView
    {
        private readonly CharacterRigView _rig;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly FootPlacement _feet = new FootPlacement();
        private readonly BodyMotion _body = new BodyMotion();
        private readonly ClipPlayback _clip = new ClipPlayback();

        private CharacterAssembly _assembly;
        private WeaponAssembly _weapon;
        private AppearanceSet _appliedAppearance;
        private float _appliedHeight;
        private ushort _appliedWeaponId;
        private bool _hasAppliedWeapon;

        public CharacterView(
            CharacterRigView rig,
            PlayerNetworkBridge bridge,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler)
        {
            _rig = rig;
            _bridge = bridge;
            _assembler = assembler;
            _weaponAssembler = weaponAssembler;
        }

        /// <summary>Арматура персонажа. У уничтоженного объекта равна <c>null</c>.</summary>
        public CharacterRigView Rig => _rig;

        /// <summary>Постановка стоп этого персонажа. Ведёт её шагатель.</summary>
        public FootPlacement Feet => _feet;

        /// <summary>Вторичное движение: кисти, качание и наклон корпуса, присед, голова.</summary>
        public BodyMotion Body => _body;

        /// <summary>Позиция внутри играющего клипа. Пока он играет, верхом тела владеет он.</summary>
        public ClipPlayback Clip => _clip;

        /// <summary>
        /// Куда смотрит игрок: курс и наклон в радианах. Своему персонажу — прямо
        /// из предсказания, чужому — синхронизируемым полем моста.
        /// </summary>
        public float2 Look => IsAlive ? _bridge.Look : float2.zero;

        /// <summary>Свой ли это персонаж. Отладочные клавиши дёргают только своего.</summary>
        public bool IsOwner => IsAlive && _bridge.IsOwner;

        /// <summary>
        /// Включён ли у персонажа боевой режим в этом тике.
        /// </summary>
        /// <remarks>
        /// Ответ берётся у моста целиком, а не считается здесь сравнением границы режима
        /// с номером тика: у чужого игрока граница задана <b>его</b> счётчиком тиков, а он
        /// на каждой машине свой.
        /// </remarks>
        public bool IsCombatMode(uint tick)
        {
            return IsAlive && _bridge.IsInCombatMode(tick);
        }

        /// <summary>Идёт ли у персонажа скользящий рывок в указанном тике.</summary>
        public bool IsDodging(uint tick)
        {
            return IsAlive && _bridge.IsDodging(tick);
        }

        /// <summary>Курс, зафиксированный симуляцией на старте текущего рывка.</summary>
        public float DodgeYaw => IsAlive ? _bridge.DodgeYaw : 0f;

        /// <summary>Текущее действие только для отображения и отладочных гизмо.</summary>
        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            if (IsAlive == false)
            {
                actionId = 0;
                phaseIndex = 0;
                comboIndex = 0;
                lockedYaw = 0f;

                return false;
            }

            return _bridge.TryGetCombatAction(out actionId, out phaseIndex, out comboIndex, out lockedYaw);
        }

        /// <summary>
        /// Стоит ли персонаж на опоре, как это посчитала симуляция.
        /// </summary>
        /// <remarks>
        /// Отображение берёт флаг отсюда, а не выводит щупом: щуп находит землю за метр
        /// до касания, и присед при ударе успевал распрямиться ещё в полёте.
        /// </remarks>
        public bool IsGrounded => IsAlive && _bridge.IsGrounded;

        /// <summary>
        /// Форма столкновений, как её прислал сервер: радиус и высота. Её рисует гизмо.
        /// </summary>
        /// <remarks>
        /// Габарит собранной модели с этой формой <b>не совпадает и не должен</b>: кисти
        /// и стопы обязаны выходить за коробку, иначе шаг не читается. Поэтому расхождение
        /// не запрещается тестом, а показывается гизмо.
        /// </remarks>
        public MovementBody Shape => IsAlive ? _bridge.Body : default(MovementBody);

        /// <summary>Жив ли ещё объект на сцене.</summary>
        public bool IsAlive => _rig != null && _bridge != null;

        public void Update(uint tick)
        {
            if (IsAlive == false)
                return;

            ApplyHeight();
            ApplyAppearance();
            ApplyWeapon(tick);

            if (_assembly != null)
                _assembly.FitTorso();
        }

        public void Destroy()
        {
            DestroyWeapon();

            if (_assembly == null)
                return;

            _assembly.Destroy();
            _assembly = null;
        }

        /// <remarks>
        /// Пустой набор означает «сервер ещё не прислал внешность», и это обычное
        /// состояние первых кадров после спавна, а не ошибка. Пересборка идёт только
        /// на смену набора: сравнение шести номеров и шести цветов дешевле, чем создание
        /// объектов, и уж точно дешевле, чем мигание персонажа каждый кадр.
        /// </remarks>
        private void ApplyAppearance()
        {
            AppearanceSet appearance = _bridge.Appearance;

            if (appearance.IsFilled() == false)
                return;

            if (_assembly != null && appearance.SameAs(_appliedAppearance))
                return;

            Destroy();

            _appliedAppearance = appearance;
            _assembly = _assembler.Assemble(_rig, appearance);
        }

        /// <summary>Держит на персонаже модель его оружия и её состояние «в руке» или «убрано».</summary>
        /// <remarks>
        /// Оружие пересобирается только на смену номера, а состояние ставится каждый кадр:
        /// проверка внутри сборки отсекает повторы, а решает, вынуто ли оружие, симуляция.
        ///
        /// Ноль означает «оружия нет», и это обычное состояние первых кадров после спавна:
        /// синхронизируемое поле ещё не приехало. Сборка на такой номер не строится вовсе.
        /// </remarks>
        private void ApplyWeapon(uint tick)
        {
            ushort weaponId = _bridge.EquippedWeaponId;

            if (_hasAppliedWeapon == false || weaponId != _appliedWeaponId)
            {
                DestroyWeapon();

                _appliedWeaponId = weaponId;
                _hasAppliedWeapon = true;
                _weapon = _weaponAssembler.Assemble(_rig, weaponId);
            }

            if (_weapon != null)
                _weapon.SetDrawn(IsCombatMode(tick));
        }

        private void DestroyWeapon()
        {
            if (_weapon == null)
                return;

            _weapon.Destroy();
            _weapon = null;
        }

        /// <remarks>
        /// Масштаб выводится из высоты формы, а не проставляется руками в префабе.
        /// Ровно на этом расхождении в вехе M2 уже наступили: меш капсулы радиусом 0.5
        /// разъехался с формой радиусом 0.4, и увидеть это можно было только глазами
        /// у стены.
        /// </remarks>
        private void ApplyHeight()
        {
            MovementBody body = _bridge.Body;

            if (body.Height <= 0f || Mathf.Approximately(body.Height, _appliedHeight))
                return;

            _appliedHeight = body.Height;
            _rig.transform.localScale = Vector3.one * CharacterRigConstants.ScaleFor(body.Height);
        }
    }
}
