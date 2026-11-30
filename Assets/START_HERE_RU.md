# RTS-прототип — начало работы

Проект использует Unity 6.0, Universal Render Pipeline и старый Input Manager (`UnityEngine.Input`). В нём уже подготовлены скрипты для камеры, погоды, выделения отрядов и движения выбранных юнитов.

## Настройка ввода и VS Code

В `Project Settings > Player > Other Settings > Configuration` значение `Active Input Handling` должно быть `Input Manager (Old)`. Эта настройка уже записана в проект; если Unity попросит перезапустить редактор, согласитесь.

Чтобы открывать C#-скрипты в VS Code, выберите `Edit > Preferences > External Tools > External Script Editor > Visual Studio Code`. В VS Code установите расширение Unity.

## Подготовка сцены

1. Откройте `Assets/Scenes/SampleScene`. Сохраните копию как `Assets/Scenes/MainScene`.
2. Создайте `3D Object > Plane`, назовите `Ground`, задайте `Position = (0, 0, 0)` и `Scale = (10, 1, 10)`. В `Layer` выберите `Ground`.
3. Создайте материал в `Assets/Materials`, назовите `Ground`. У материала выберите шейдер `Universal Render Pipeline/Lit`, задайте зелёный `Base Map` и установите `Smoothness = 0`. Перетащите материал на плоскость.
4. Создайте пустой объект `CameraView` в нулевой позиции. Перетащите `Main Camera` внутрь него. Для камеры задайте локальные `Position = (0, 30, -10)` и `Rotation = (40, 0, 0)`. Добавьте `CameraController` на `CameraView`.
5. Добавьте `SelectController` на `Main Camera`. В Inspector назначьте `Ground` в `Ground Mask`, а `Player` в `Player Mask`.
6. Создайте объект юнита или импортируйте модель. На корневой объект добавьте `Box Collider`, `Nav Mesh Agent` и `SelectableUnit`; назначьте ему слой `Player`. Добавьте дочерний объект с именем `SelectionIndicator` и отключите его до выбора. Коллайдеры дочерних объектов тоже должны быть на слое `Player`.
7. На `Ground` добавьте компонент `NavMeshSurface`, в `Layer Mask` оставьте только `Ground` и нажмите `Bake`. Если компонента нет в списке, убедитесь, что пакет `AI Navigation` установлен через Package Manager.
8. Для погоды создайте `Particle System` дочерним объектом `CameraView`, локальная позиция `(0, 40, 0)`. Добавьте `WeatherController`, назначьте ему систему частиц и `Directional Light`. Начальные параметры эффекта: `Start Speed = 0`, `Gravity Modifier = 1`, форма `Circle`, радиус примерно `20`, `Play On Awake` выключен.

## Управление

- `WASD` или стрелки — перемещение камеры.
- `Q` / `E` — поворот камеры.
- `Shift` — ускоренное перемещение.
- Колесо мыши — приближение и отдаление.
- Зажать левую кнопку и протянуть по карте — выбрать юниты.
- Правая кнопка мыши по карте — отправить выбранные юниты к точке.

Для движения юнитам нужна запечённая NavMesh. Пока подходящих моделей нет, можно использовать кубы и другие стандартные примитивы Unity.

## Какие ассеты понадобятся

Скачивать ассеты для первого запуска не требуется. Когда базовая сцена заработает, достаточно добавить:

- одну простую модель танка или машины для юнитов, желательно FBX/OBJ с текстурами;
- набор низкополигональных деревьев, камней и кустов для декора карты;
- по желанию текстуру дождя или снега; простую погоду можно оставить на стандартных частицах Unity.

Импортированные модели кладите в `Assets/Models/Units`, окружение — в `Assets/Models/Environment`, изображения текстур — в `Assets/Textures`. Материалы проекта держите в `Assets/Materials`, готовые префабы — в `Assets/Prefabs`, эффекты — в `Assets/VFX`.

Если скачан `.unitypackage`, импортируйте его через `Assets > Import Package > Custom Package` или через `Package Manager > My Assets`; не распаковывайте содержимое мимо папки `Assets`.
