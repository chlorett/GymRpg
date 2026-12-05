# Промпт для Софії (вставити на початок чату з будь-яким ШІ)

> **Що прикріпити до чату разом із цим промптом:**
> 1. Файл `UI_CONTRACT.md`
> 2. Файл `MyApp.Wpf/Resources/Styles.xaml`
> 3. Скріншоти макетів Вкладки 1 («Головна / Training Hub») і Вкладки 2 («Календар») — або відкрити `pulseforge_ui_preview.html`

---

## Текст промпта (скопіюй і встав у свій ШІ):

```text
Ти допомагаєш оновити WPF XAML інтерфейс у командному проєкті PulseForge (C# / .NET / WPF / MVVM).
Уважно прочитай прикріплений файл UI_CONTRACT.md та MyApp.Wpf/Resources/Styles.xaml.

МОЯ ЗОНА ВІДПОВІДАЛЬНОСТІ (редагуй ТІЛЬКИ ці файли):
1. Вкладка 1 — MyApp.Wpf/Views/Tabs/HomeTabView.xaml (+ .xaml.cs)
   Зроби повноцінний екран «Головна (Training Hub)» за макетом:
   - Верхній акцентний банер «Готовий до тренування?» з кнопкою «+ Нове тренування» (відкриває TrackWorkoutWindow).
   - Ліва колонка:
     * Картка «Training Hub» — список шаблонів тренувань (підключи існуючий WorkoutTemplatesViewModel) + кнопки «Створити шаблон» (CreateTemplateWindow) та «Каталог вправ» (ExerciseCatalogWindow).
     * Міні-блок «Найближчі тренування» (підключи WorkoutSessionsViewModel).
   - Права колонка:
     * Картка «Мій прогрес та цілі» — прогрес рівня/XP через AppProgressBar (UserProgressViewModel).
     * Картка «Топ-3 лідерборду» — прев’ю перших 3 атлетів (LeaderboardViewModel).
     * Картка «Остання активність» — останні виконані тренування.

2. Вкладка 2 — MyApp.Wpf/Views/Tabs/CalendarTabView.xaml (+ .xaml.cs)
   Зроби повноцінний екран «Календар тренувань» за макетом:
   - Перемикач місяця та сітка календаря (можна використати стилізований Calendar Style="{StaticResource AppCalendar}" або сітку днів тижня з позначками тренувань і днів відпочинку на основі WorkoutSessionsViewModel / MicrocycleViewModel).
   - Нижній ряд (2 картки):
     * «Підсумок за місяць» (кількість тренувань, заплановані сесії, виконані сесії — StatCardBorder).
     * «Найближчий тиждень / Мікроцикл» зі списком запланованих тренувань і кнопкою «Відкрити планувальник мікроциклу» (MicrocyclePlannerWindow).

3. Модальні вікна (привести до єдиного стилю UI_CONTRACT.md — замінити сирі TextBox/CheckBox/GroupBox/ProgressBar на FieldTextBox, FieldComboBox, AppDatePicker, AppCheckBox, AppGroupBox, AppProgressBar, AppDataGrid, PrimaryButton, SecondaryButton, ErrorMessageText, SuccessMessageText):
   - MyApp.Wpf/Views/CreateTemplateWindow.xaml
   - MyApp.Wpf/Views/WorkoutTemplatesWindow.xaml
   - MyApp.Wpf/Views/ExerciseCatalogWindow.xaml
   - MyApp.Wpf/Views/WorkoutSessionsWindow.xaml
   - MyApp.Wpf/Views/MicrocyclePlannerWindow.xaml
   - MyApp.Wpf/Views/ProfileWindow.xaml

СУВОРІ ОБМЕЖЕННЯ:
1. НЕ редагуй MainWindow.xaml, MainWindow.xaml.cs, Resources/Styles.xaml, MyApp.Application, MyApp.Domain, MyApp.Infrastructure, MyApp.Tests та чужі Views.
2. ЗАБОРОНЕНО хардкодити HEX-кольори (#...), FontFamily або писати власні ControlTemplate всередині XAML-вкладок. Використовуй ТІЛЬКИ готові ресурси з UI_CONTRACT.md (Styles.xaml).
3. Усі ViewModel вже зареєстровані в DI (App.xaml.cs) як Transient — просто додавай потрібні ViewModel у конструктор HomeTabView / CalendarTabView або створи легкий композитний ViewModel, якщо потрібно (тоді не забудь зареєструвати його в App.xaml.cs).
4. Після кожної зміни перевір збірку та тести:
   dotnet build MyApp.Wpf/MyApp.Wpf.csproj
   dotnet test MyApp.slnx
   Має бути 0 помилок і всі тести зелені.
```
