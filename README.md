# VFX Flipbook Baker

**English** · [Русский](#русский-russian)

Unity Editor tool that bakes a custom **VFX** (Particle System / VFX Graph) into a single transparent
**PNG sprite-sheet** (flipbook) via deterministic time-sampling. Built for converting purchased or
authored 3D Unity VFX (explosions, heal auras, lightning) into 2D sprites for another project —
including non-Unity 2D engines.

> The output is a plain PNG grid, so the destination engine / render pipeline does not matter.

## Install

Unity → **Window ▸ Package Manager ▸ + ▸ Add package from git URL…**

```
https://github.com/Kan2nist/vfx-flipbook-baker.git
```

## Use

1. Open **Tools ▸ VFX ▸ Flipbook Baker**.
2. Pick the effect — drag a scene object or a project prefab into **Effect**, press **Use Selection**,
   or **Select from project…** for a filtered list of every effect prefab in the project.
3. Configure: frame count (16 / 25 / 64 / custom), loop mode (one-shot / loop) + optional duration
   override, camera axis, render size, and **Alpha** mode.
4. **Preview** → bakes to a temporary PNG and shows the sheet in the window.
5. **Save** → writes the sprite-sheet PNG to the Save path once you are happy with it.

### Alpha modes
- **Transparent** — one render on a transparent background. Correct for alpha-blended effects (smoke, dust).
- **Dual-background** — renders on black and white and recovers alpha from the difference. Correct for
  additive effects (sparks, explosions, lightning), which a single transparent pass cannot represent.

### Loop mode
- **One-shot** — the effect plays once; length = its `duration` + the longest particle lifetime (the
  fade-out tail is captured in full).
- **Loop** — the effect repeats forever; length = one loop period (the sheet tiles seamlessly).
- **Duration override** — type a value > 0 to set the length manually when the auto value is wrong.

## How it works

- **Deterministic time-sampling**, not real-time playback — each frame jumps to an absolute time
  (`ParticleSystem.Simulate`, or `Reinit` + `Simulate` stepping for VFX Graph), with a fixed seed.
- **Isolated preview scene** — the effect is copied into a throwaway scene with a transparent-background
  capture camera; your open scene is never touched.
- **Two-pass framing** — bounds are measured across every frame first, then the camera is fitted once so
  the whole animation stays aligned in the grid.

## Backends

- **Particle System (Shuriken)** — always available, exact deterministic sampling.
- **VFX Graph** — optional add-on assembly, auto-enabled only when `com.unity.visualeffectgraph` is
  installed, so Shuriken-only projects never pull in VFX Graph. GPU simulation is best-effort deterministic.

## Roadmap

Post/bloom + HDR capture, free-orbit camera, multi-angle sheets, uniform crop, power-of-two output.

## License

MIT — see [LICENSE.md](LICENSE.md).

---

# Русский (Russian)

[English](#vfx-flipbook-baker) · **Русский**

Инструмент Unity Editor, который запекает кастомный **VFX** (Particle System / VFX Graph) в один
прозрачный **PNG спрайт-шит** (flipbook) детерминированным семплингом по времени. Сделан для конвертации
покупных или своих 3D Unity-VFX (взрывы, хил-ауры, молнии) в 2D-спрайты для другого проекта — включая
не-Unity 2D-движки.

> Выход — обычная PNG-сетка, поэтому движок / рендер-пайплайн назначения не важен.

## Установка

Unity → **Window ▸ Package Manager ▸ + ▸ Add package from git URL…**

```
https://github.com/Kan2nist/vfx-flipbook-baker.git
```

## Использование

1. Открой **Tools ▸ VFX ▸ Flipbook Baker**.
2. Выбери эффект — перетащи объект сцены или префаб проекта в **Effect**, нажми **Use Selection**, или
   **Select from project…** для отфильтрованного списка всех эффект-префабов проекта.
3. Настрой: число кадров (16 / 25 / 64 / своё), loop mode (one-shot / loop) + опц. override длительности,
   ось камеры, размер рендера и режим **Alpha**.
4. **Preview** → запекает во временный PNG и показывает лист в окне.
5. **Save** → пишет PNG спрайт-шит по пути сохранения, когда результат устраивает.

### Режимы Alpha
- **Transparent** — один рендер на прозрачном фоне. Корректно для alpha-blended (дым, пыль).
- **Dual-background** — рендер на чёрном и белом, alpha восстанавливается из разницы. Корректно для
  аддитивных эффектов (искры, взрывы, молнии), которые один прозрачный пасс передать не может.

### Loop mode
- **One-shot** — эффект играет раз; длина = его `duration` + самое долгое время жизни частицы
  (хвост затухания снимается полностью).
- **Loop** — эффект повторяется вечно; длина = один период петли (лист тайлится бесшовно).
- **Duration override** — впиши значение > 0, чтобы задать длину вручную, когда авто-значение неверно.

## Как это работает

- **Детерминированный семплинг по времени**, не real-time проигрывание — каждый кадр прыгает в абсолютное
  время (`ParticleSystem.Simulate`, или `Reinit` + `Simulate` для VFX Graph), с фиксированным сидом.
- **Изолированная preview-сцена** — эффект копируется в одноразовую сцену с камерой на прозрачном фоне;
  открытая сцена не трогается.
- **Two-pass фрейминг** — сначала меряются границы по всем кадрам, потом камера подгоняется один раз, чтобы
  вся анимация была выровнена в сетке.

## Бэкенды

- **Particle System (Shuriken)** — всегда доступен, точный детерминированный семплинг.
- **VFX Graph** — опциональная addon-сборка, авто-включается только при установленном
  `com.unity.visualeffectgraph`, так что Shuriken-only проекты не тянут VFX Graph. GPU-симуляция —
  best-effort детерминизм.

## Планы

Post/bloom + HDR-захват, камера свободной орбиты, мультиугол (несколько листов), единый crop, power-of-two.

## Лицензия

MIT — см. [LICENSE.md](LICENSE.md).
