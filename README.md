# We Were a Tribe · Мы были племенем

Игровой прототип для Windows x64, альфа **0.6.0b.12**. Игрок управляет стоянкой, распределяет задачи и помогает общине пережить смену сезонов.

## Запуск в Unity

1. Установите Unity 6000.6.6f1 с поддержкой сборки для Windows.
2. Через Unity Hub откройте папку [unity-camp](unity-camp).
3. Дождитесь импорта ресурсов, откройте сцену [Assets/Main.unity](unity-camp/Assets/Main.unity) и нажмите Play.

Для первой партии выберите степь, весну и код карты 1. Пробел переключает паузу, Tab меняет скорость, M открывает атлас.

## Сборка для Windows

В редакторе откройте GamePilot → Prepare scene и соберите проект через Build Profiles. Для сборки из терминала закройте редактор, перейдите в каталог unity-camp и укажите в переменной окружения UNITY_EDITOR полный путь к Unity.exe. Потребуется Node.js.

~~~sh
node unity.cjs check
node unity.cjs build
~~~

Результат сборки появится в папке Build рядом с Game.exe и Game_Data. Для переноса игры скопируйте всю папку.

[План разработки и сценарии проверки](unity-camp/DEVELOPMENT.md) · [Сведения о звуковых материалах First Light](unity-camp/Music-Credits.txt)
