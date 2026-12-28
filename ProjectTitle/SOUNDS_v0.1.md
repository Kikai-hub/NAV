# NAV: звуки для замены

Сейчас часть звуков в игре **временные**: они сгенерированы кодом (шум и тоны). Этот файл описывает каждый, чтобы их можно было сгенерировать или найти и подменить.

## Как заменить (без кода)

1. Положить файл (или несколько вариантов) в папку `Assets/NAV/Resources/Audio/<имя>/`.
2. Запустить игру. Всё, что лежит в папке, играет вместо временного звука; из нескольких файлов берётся случайный.
3. Чтобы вернуть временный звук, убрать файлы из папки.

Имена файлов любые. Формат: `.wav` (44,1 кГц, 16 бит) или `.ogg`. Звуки в мире (всё, кроме `village_horn`, `dialogue_blip` и `thunder`) делать **моно**, иначе они не будут звучать из своей точки. Без тишины в начале: удар должен начинаться с первой миллисекунды. Лицензия должна разрешать коммерческое использование (CC0 или купленный пак).

В колонке «Промпт» английский текст для генераторов (ElevenLabs Sound Effects и т. п.) и для поиска (freesound.org, Sonniss GDC, Pixabay).

Приоритет: **1** слышно постоянно, **2** часто, **3** редко.

## Что уже заменено (2026-12-20, записи разработчика)

Все папки из таблиц ниже заполнены, кроме `piece_placed` (пока временный стук). Голоса раздельные:
`dialogue_blip/male` и `dialogue_blip/female` (фразы бормотания, гаснут, когда реплика допечатана),
`player_hurt/male` и `player_hurt/female` (по полу персонажа). Из нескольких файлов берётся случайный,
один и тот же дважды подряд не играет. Исходники нарезаны и выровнены по громкости.
**Перед релизом проверить лицензии** скачанных файлов.

## Деревня

| Папка | Что и когда звучит | Длина | Вариантов | Приоритет | Промпт / поиск |
|---|---|---|---|---|---|
| `build_hammer` | Плотник стучит молотом на стройке, раз в ~1 с | 0,2–0,4 с | 4–6 | 1 | single wooden mallet strike on a timber beam, dry, close, no reverb |
| `piece_placed` | Кусок дома встал на место (бревно, стена, крыша) | 0,4–0,8 с | 3 | 1 | heavy wooden log set down and knocked into place, solid thud with creak |
| `axe_chop` | Лесоруб бьёт топором по стволу и пню | 0,3–0,5 с | 4–6 | 1 | axe chopping into a tree trunk, single hit, wood chips, outdoor |
| `gather_rustle` | Травница срывает травы, готовит за столом; охотник разделывает и вялит | 0,4–0,8 с | 3–4 | 2 | hands picking herbs and leaves, soft dry rustle |
| `bow_shot` | Охотник выпускает стрелу | 0,3–0,5 с | 2–3 | 2 | wooden bow release, string twang and arrow whoosh, short |
| `gate_creak` | Открывается или закрывается дверь или ворота | 0,7–1,2 с | 3 | 2 | old wooden gate opening, short creak of wooden hinge |
| `village_horn` | Деревня основана или выросла (играет всем, не из точки) | 2–4 с | 1 | 2 | medieval slavic war horn call, two rising notes, warm, distant hall |
| `dialogue_blip` | «Бормотание», пока печатается реплика в диалоге | 0,05–0,09 с | 5–8 | 2 | very short soft human mumble syllable, neutral, dry |

Для `dialogue_blip` удобно нарезать из одной записи отдельные слоги «ба», «му», «э».

## Бой и рубка (игрок)

| Папка | Что и когда звучит | Длина | Вариантов | Приоритет | Промпт / поиск |
|---|---|---|---|---|---|
| `hit_wood` | Удар топором по дереву | 0,3–0,4 с | 4–6 | 1 | axe hitting a tree, hollow knock with splintering crack |
| `hit_stone` | Кирка по камню и руде | 0,3–0,5 с | 4–6 | 1 | pickaxe hitting rock, bright metallic clink with gravel |
| `hit_flesh` | Удар по зверю | 0,2–0,3 с | 4 | 1 | weapon impact on animal body, soft heavy thump, not gory |
| `hit_dull` | Удар не тем инструментом или по непонятному | 0,15–0,25 с | 3 | 2 | dull wooden clunk, muted impact |
| `swing` | Взмах оружием (только у классов без своих записей) | 0,25–0,35 с | 4 | 2 | fast weapon swing whoosh, air only |
| `player_hurt` | Игрок получает урон | 0,2–0,4 с | 4 | 1 | male short grunt of pain, restrained, no words |
| `block` | Удар принят на щит или оружие | 0,2–0,4 с | 3 | 2 | blow blocked by wooden shield, thud with leather |
| `parry` | Точное отражение | 0,3–0,5 с | 2–3 | 3 | sharp metal parry, ringing clash |
| `tree_fall` | Дерево валится | 2–3 с | 2–3 | 1 | tree falling, long wood creak then heavy crash into ground with leaves |

## Звери: рычание на замахе (2026-12-27, настоящие записи)

Папки `creature_windup/<голос>/`. Голос зверя задан в его префабе, компонент `CreatureAudio`, поле Voice. Добавить вариант: положить файл в
папку. Моно, 0,4–1,4 с, без тишины в начале.

Все записи CC0 (коммерческое использование разрешено, указывать автора не обязательно). Взяты из файлов прослушивания (OGG), нарезаны,
немного изменены по высоте и выровнены по громкости. Лицензии проверены на страницах 2026-12-27.

| Файлы | Что это | Автор и источник |
|---|---|---|
| `wolf` 1–4 | собака рычит | DaniloSFX, https://freesound.org/s/672732/ |
| `wolf` 5 | она же | DaniloSFX, https://freesound.org/s/672736/ |
| `bog_lurker` 1–4 | собака рычит над миской, понижено | coldvet, https://freesound.org/s/404920/ |
| `leopard` 1 | злая тигрица | eZZin, https://freesound.org/s/811790/ |
| `leopard` 2–3 | пантера, из архива киноэффектов | craigsmith, https://freesound.org/s/675428/ |
| `boar` 1–2 | свинья, похоже на рык | TheKingOfGeeks360, https://freesound.org/s/842313/ |
| `boar` 3–5 | свинья всхрапывает | JarredGibb, https://freesound.org/s/233165/, /233162/, /233184/ |
| `volkolak` 1–2 | медведь, понижено | U.S. Fish & Wildlife Service, выложил AntumDeluge, https://opengameart.org/content/bear-growls |

## Погода

| Папка | Что и когда звучит | Длина | Вариантов | Приоритет | Промпт / поиск |
|---|---|---|---|---|---|
| `thunder` | Гроза | 3–6 с | 3–5 | 2 | distant rolling thunder, no rain |

## Леший (настоящие записи с 2026-12-28, меняются иначе)

Это уже файлы: `Assets/NAV/Audio/Leshy/`. Чтобы заменить, положить новый файл **с тем же именем поверх старого** или перетащить свой клип в `Assets/NAV/ScriptableObjects/Audio/LeshySoundSet.asset`.

| Файл | Что звучит | Длина | Промпт |
|---|---|---|---|
| `Leshy_Omen_Whistle_1–2` | Знак: лес злится, Леший идёт | 2–3 с | eerie distant whistle in a deep forest, supernatural |
| `Leshy_Omen_Creak_1–2` | Знак: скрип из чащи | 2–3 с | huge old tree creaking and groaning in the woods |
| `Leshy_Presence_Loop` | Рядом с ним, **петля** | 6–10 с | living tree creature breathing, wood creaks, leaves, low hum, seamless loop |
| `Leshy_Roar_1–2` | Рёв | 3–5 с | giant forest spirit roar, wood and animal blended, deep |
| `Leshy_Footstep_1–3` | Шаг | 0,5–1 с | giant wooden creature footstep, heavy thud with roots cracking |
| `Leshy_SlamWindup_1–2` | Замах перед ударом | 1–1,5 с | large branches straining and creaking, wind up |
| `Leshy_SlamImpact_1–2` | Удар о землю | 1–2 с | massive ground slam, deep boom, wood crack, debris |
| `Leshy_Hurt_1–3` | Получил урон | 0,6–1,2 с | wooden creature grunt of pain, splintering |
| `Leshy_DeathCreak` | Падает замертво | 3–4 с | long creak of a huge tree starting to fall |
| `Leshy_DeathImpact` | Тело ударяется о землю | 1–2 с | enormous trunk hitting the ground |

## Уже настоящие записи (менять не обязательно)

- **Шаги игрока:** пак The Sound Guild, настраиваются в `ScriptableObjects/Audio/FootstepProfile.asset`.
- **Взмахи по классам оружия:** пак Whooshes SFX, `ScriptableObjects/Audio/SwingSoundSet.asset`.
- **Фон (лес, ветер, дождь, ночь):** пак Nature - Essentials, назначается в ассетах биомов и в `AmbienceController`.
- **Плеск воды:** клипы на `WaterInteraction`.

## Чего в игре пока нет

Файлы для этих звуков можно найти заранее, но одной папки мало: каждый ещё надо подключить в коде.

| Звук | Приоритет | Промпт |
|---|---|---|
| Укус зверя (щелчок челюстей), визг от боли, смерть | 2 | wolf jaws snap / wolf yelp of pain / dying whimper |
| Пила по дереву (плотник за верстаком) | 2 | hand saw cutting wood, two strokes |
| Посадка ростка, копание | 2 | shovel digging soil, small pat of earth |
| Кипение горшка у травницы, **петля** | 3 | small clay pot simmering, seamless loop |
| Треск огня у вешал | 3 | small fire crackling, seamless loop |
| Квест взят / выполнен | 2 | short gusli motif, quest accepted / completed |
| Выбор ответа и наведение в диалоге | 3 | soft wooden UI click |
| Голоса жителей: привет, испуг, боль, смерть | 3 | short slavic villager vocalizations, no words |
| Музыка деревни (день и ночь) | 3 | calm slavic folk ambient, gusli and flute, loop |

## Музыка (временная, 2026-12-20)

Паки «Free 25 Fantasy RPG Tracks» Vol. 1 и 3. Список треков по местам: `Assets/NAV/Resources/MusicLibrary.asset`
(заменить трек — перетащить другой в инспекторе; пересобрать списки по умолчанию — NAV > Audio > Set Up Music).
В мире между треками 80–160 секунд тишины; в главном меню треки идут подряд; при злом Лешем музыка затихает.

## Замена затычек (2026-12-28: сделано, принято разработчиком)

**Проверка** (код, ассеты, префабы, сцена): синтезированных звуков, которые реально играют, 20: 19 у Лешего и `piece_placed`.
Звуки из кода (`PlaceholderCombatAudio`, `PlaceholderWeatherAudio`, `VillageAudio`) больше нигде не слышны: их папки заполнены.
Пустые поля фона есть только у пустыни и вечной мерзлоты, этих биомов в игре пока нет.
Источник и лицензия **не записаны** у файлов во всех папках `Resources/Audio`, кроме `creature_windup`.

Все файлы ниже - CC0, проверено на странице каждого 2026-12-28. Взяты файлы прослушивания (OGG), нарезаны, часть смешана и
замедлена, громкость выровнена. Новые звуки Лешего лежат в `Assets/NAV/Audio/Leshy/`; старые
синтезированные удалены.

| Звук Лешего | Берём | Автор и источник |
|---|---|---|
| Знак: скрип, 2 шт. | скрипит дерево в лесу Патагонии | felix.blume, https://freesound.org/s/140047/ |
| Знак: свист, 2 шт. | жуткий свистящий ветер | craigsmith, https://freesound.org/s/675715/ |
| Рядом с ним, петля | «дыхание» аккордеона + ветки трутся на ветру | vrodge, https://freesound.org/s/119515/ ; HMTSCCSound, https://freesound.org/s/554651/ |
| Рёв, 2 шт. | низкий рык, поверх треск дерева | uagadugu, https://freesound.org/s/222523/ ; JappeHallunken, https://freesound.org/s/501303/ |
| Шаг, 3 шт. | шаг великана, ломающий ветки | DasWaff, https://freesound.org/s/721601/ |
| Замах, 2 шт. | медленный скрип дерева | peridactyloptrix, https://freesound.org/s/218163/ |
| Удар о землю, 2 шт. | падение тяжёлой туши + треск дерева | Breviceps, https://freesound.org/s/457531/ ; JappeHallunken, https://freesound.org/s/501303/ |
| Получил урон, 3 шт. | треск дерева + короткий кусок рыка | JappeHallunken, https://freesound.org/s/501302/ ; uagadugu, https://freesound.org/s/222523/ |
| Падает замертво | скрип и стон падающей ели | Kinoton, https://freesound.org/s/494071/ |
| Тело ударилось о землю | её же удар о землю | тот же файл |

| Стройка | Берём | Автор и источник |
|---|---|---|
| `piece_placed`, 3 шт. | падает бревно | ventousawins, https://freesound.org/s/681416/ ; KrystianPawlowski, https://freesound.org/s/584891/ |

Отсеяно: 204912 (смешан с медвежьим рёвом неизвестного происхождения), 354182 (автор просит об особых условиях).

Из этих же записей сделаны:

| Папка | Что звучит | Из чего |
|---|---|---|
| `hit_dull` 1-3 | удар по тому, что сейчас не добыть; вместо металлического | 584891, глухой стук бревна |
| `ui_click`, `ui_back`, `ui_hover` | кнопки главного меню, паузы, настроек и экрана смерти: нажатие, назад, наведение | 681416, короткий деревянный щелчок |

**Варианты из одной записи.** Если в папке ударов меньше 5 файлов, игра сама делает из каждого ещё 5: быстрее, медленнее, глуше, резче и
короче, с развёрнутым хвостом (`SoundVariants`). Удар целиком задом наперёд не используется: он звучал бы с опозданием. Так звучат
`hit_wood`, `hit_flesh`, `hit_stone`, `hit_dull`, `swing`, `parry`, `axe_chop`, `piece_placed`.
