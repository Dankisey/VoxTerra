---
paths: ["**/World/**/*.cs", "**/Systems/*.cs", "**/*System.cs", "**/*Job.cs"]
---

<a id="детерминизм"></a>

# Determinism

<a id="генератор-расходится-без-запрещённых-функций"></a>

## Generator diverges without banned functions

math.normalize may use rsqrt with a platform-specific approximation. In the generator, compute length with sqrt and normalize by dividing by it. Sqrt is correctly rounded; rsqrt and transcendental functions are forbidden.

<a id="баффпарирование-не-истекают"></a>

## Buff or parry never expires

IteratingSystem executes an unremoved request every tick. Setting the deadline to “now + duration” moves it forward each tick. Smoke stayed at 899 this way; the client fluctuated between 895–899.

Add each new request to CleanupCombatEffectRequestsSystem in the same change. Run two ticks: the deadline must not move. An old defense cleanup regression expected 910 but got 911 without cleanup. Defense now uses statuses.

<a id="replay-даёт-другой-результат"></a>

## Replay gives a different result

Entitas creation order differs on server and client. Before order-dependent calculations (capsules, resources, area damage), sort by NetworkId, not creationIndex. Use a deterministic random key, not UnityEngine.Random.

<a id="burst-меняет-последний-бит"></a>

## Burst changes the last bit

Fast-math folds a*b+c into FMA with different rounding. Generation uses FloatMode.Strict. Only the generator requires cross-platform bit identity. Prediction must reproduce its own replay and reconcile with the server.

<a id="burst-и-readonly-struct"></a>

## Burst and readonly struct

**Symptom:** a Burst job fails with “The UNKNOWN_OBJECT_TYPE has been declared as [ReadOnly] in the job, but you are writing to it” or `NullReferenceException`, although nothing writes to the marked container. The same code passes without Burst (`BurstCompiler.Options.EnableBurstCompilation = false`). One failed job breaks neighboring tests.

**Cause:** a `[ReadOnly] NativeArray<T>` field where `T` is a `readonly struct` (2026-10-04, `PathBodyClass` in `PathGraphBuildJob`, Burst in Unity 6000.3). The same array works without `[ReadOnly]` or with a regular `struct`.

**Fix:** use regular `struct` elements in job native containers; their fields may be `readonly`. Isolate the cause: disable Burst globally, then remove `[BurstCompile]` from one job at a time.
