# Промпт для Дениса (вставити на початок чату з будь-яким ШІ)

> **Що прикріпити до чату разом із цим промптом:**
> 1. Файл `UI_CONTRACT.md`
> 2. Файл `MyApp.Wpf/Resources/Styles.xaml`
> 3. Скріншот макета Вкладки 3 («Global Leaderboard / Рейтинги») — або відкрити `pulseforge_ui_preview.html`

---

## Текст промпта (скопіюй і встав у свій ШІ):

```text
Ти допомагаєш оновити WPF XAML інтерфейс у командному проєкті PulseForge (C# / .NET / WPF / MVVM).
Уважно прочитай прикріплений файл UI_CONTRACT.md та MyApp.Wpf/Resources/Styles.xaml.

МОЯ ЗОНА ВІДПОВІДАЛЬНОСТІ (редагуй ТІЛЬКИ ці файли):
1. Вкладка 3 — MyApp.Wpf/Views/Tabs/LeaderboardTabView.xaml (+ .xaml.cs)
   Зроби повноцінний екран «Глобальний рейтинг, зали та дуелі» за макетом:
   - Заголовок «Глобальний рейтинг атлетів» (FormTitle) + панель фільтрів (FieldComboBox / FieldTextBox) та кнопка «Оновити» (SecondaryButton).
   - Основна сітка (2 колонки: ~2* зліва, ~1* справа):
     * Зліва: AppGroupBox «Топ атлетів» з таблицею AppDataGrid (підключи існуючий LeaderboardViewModel: ранг, атлет, рівень, XP, зал/дивізіон).
     * Справа:
       - Картка «Рейтинг спортзалів» (GymStandingsViewModel або короткий список + кнопка відкриття GymStandingsWindow).
       - Картка «Мій дивізіон і кваліфікація» (HighlightCardBorder + AppProgressBar з DivisionQualificationViewModel + кнопка відкриття DivisionQualificationWindow).
       - Картка «Дуелі (Head-to-Head) та модерація» з швидкими кнопками відкриття HeadToHeadComparisonWindow та GymModerationWindow.

2. Екран зміни пароля (стартовий Split-Screen AuthWindow з 2-кроковою реєстрацією та входом уже реалізовано і підключено при запуску — його НЕ чіпай; за потреби уніфікуй також резервні LoginWindow/RegisterWindow):
   - MyApp.Wpf/Views/ChangePasswordWindow.xaml
   - MyApp.Wpf/Views/LoginWindow.xaml
   - MyApp.Wpf/Views/RegisterWindow.xaml
   Використовуй: AppWindow, CardBorder, FormTitle, FieldLabel, FieldTextBox, FieldPasswordBox, PrimaryButton, SecondaryButton, ErrorMessageText, SuccessMessageText.

3. Соціальні та адмін-модалки (привести до єдиного стилю UI_CONTRACT.md):
   - MyApp.Wpf/Views/AccountAffiliationWindow.xaml
   - MyApp.Wpf/Views/GymModerationWindow.xaml
   - MyApp.Wpf/Views/GymStandingsWindow.xaml
   - MyApp.Wpf/Views/DivisionQualificationWindow.xaml
   - MyApp.Wpf/Views/HeadToHeadComparisonWindow.xaml
   Заміни сирі TextBox, ComboBox, CheckBox, GroupBox, ProgressBar, DataGrid, кнопки й тексти помилок на готові стилі з Styles.xaml (FieldTextBox, FieldComboBox, AppCheckBox, AppGroupBox, AppProgressBar, AppDataGrid, PrimaryButton, SecondaryButton, InlineDangerButton, ErrorMessageText, SuccessMessageText).

СУВОРІ ОБМЕЖЕННЯ:
1. НЕ редагуй MainWindow.xaml, MainWindow.xaml.cs, Resources/Styles.xaml, MyApp.Application, MyApp.Domain, MyApp.Infrastructure, MyApp.Tests та чужі Views.
2. ЗАБОРОНЕНО хардкодити HEX-кольори (#...), FontFamily або писати власні ControlTemplate всередині XAML-вкладок/вікон. Використовуй ТІЛЬКИ готові ресурси з UI_CONTRACT.md (Styles.xaml).
3. Усі ViewModel вже зареєстровані в DI (App.xaml.cs) як Transient — просто додавай потрібні ViewModel у конструктор LeaderboardTabView (або створи легкий композитний ViewModel і зареєструй його в App.xaml.cs).
4. Після кожної зміни перевір збірку та тести:
   dotnet build MyApp.Wpf/MyApp.Wpf.csproj
   dotnet test MyApp.slnx
   Має бути 0 помилок і всі тести зелені.
```
