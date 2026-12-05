# PulseForge — UI/UX Design System Contract (`UI_CONTRACT.md`)

> **Обов’язковий файл для кожного учасника команди та кожного ШІ-асистента.**
> Усі екрани та вкладки `MyApp.Wpf` мають виглядати як єдина цілісна програма.

---

## 1. Залізні правила для будь-якого ШІ

1. **НЕ змінюй `MainWindow.xaml`, `MainWindow.xaml.cs`, `MyApp.Application`, `MyApp.Domain`, `MyApp.Infrastructure` та чужі файли `Views/`.**
2. **ЗАБОРОНЕНО хардкодити кольори (`#...`), шрифти (`FontFamily`), `CornerRadius` кнопок або писати власні `ControlTemplate` всередині `UserControl` чи `Window`.** Використовуй тільки ресурси з `MyApp.Wpf/Resources/Styles.xaml`.
3. **Уся бізнес-логіка — тільки в існуючих `ViewModel` (MVVM).** У `.xaml.cs` дозволено лише `InitializeComponent()`, `DataContext = viewModel;`, виклик `InitializeAsync()`/`Load...Async()` на `Loaded` і відкриття дочірніх модальних вікон через `_services.GetRequiredService<TWindow>().Show()`.
4. **DI вже налаштовано в `App.xaml.cs`:** усі `ViewModel` і всі 5 вкладок (`HomeTabView`, `CalendarTabView`, `LeaderboardTabView`, `AnalyticsTabView`, `ProfileRecoveryTabView`) зареєстровані як `Transient`. Якщо твоїй вкладці потрібна існуюча `ViewModel`, просто додай її в конструктор вкладки — `IServiceProvider` підставить її автоматично.
5. **Обов’язкова перевірка перед PR:**
   - `dotnet build MyApp.Wpf/MyApp.Wpf.csproj` → **0 помилок**
   - `dotnet test MyApp.slnx` → **усі 480+ тестів зелені**

---

## 2. Єдина палітра кольорів (`Resources/Styles.xaml`)

| Resource Key | Колір | Призначення |
|---|---|---|
| `AccentBrush` | `#C53E17` | Основний акцент PulseForge (кнопки, заголовки, активні елементи) |
| `AccentHoverBrush` | `#A83313` | Наведення на акцент |
| `AccentPressedBrush` | `#8F2B10` | Натискання на акцент |
| `WindowBackgroundBrush` | `#EEF3F9` | Фон вікон і робочої області |
| `SurfaceBrush` | `#FFFFFF` | Фон карток, таблиць і полів вводу |
| `BorderBrushLight` | `#D5DDE6` | Рамки карток, таблиць, полів |
| `TextPrimaryBrush` | `#1F2933` | Основний текст |
| `TextSecondaryBrush` | `#6B7785` | Вторинний текст, підписи, підказки |
| `ErrorBrush` | `#C62828` | Помилки валідації та видалення |
| `SuccessBrush` | `#2E7D32` | Успіх, прогрес, позитивні метрики |

---

## 3. Дозволені `StaticResource` стилі (з `ControlTemplate` та `Triggers`)

### Контейнери та картки
- `AppWindow` (`Window`) — базовий стиль для всіх модальних вікон.
- `CardBorder` (`Border`) — стандартна біла картка з тінню (`CornerRadius="10"`, `Padding="20,16"`).
- `StatCardBorder` (`Border`) — KPI-картка з тригером підсвітки рамки `AccentBrush` при `IsMouseOver`.
- `HighlightCardBorder` (`Border`) — акцентна картка з помаранчевою рамкою.
- `AccentBadgeBorder` / `SuccessBadgeBorder` / `WarningBadgeBorder` / `DangerBadgeBorder` (`Border`) — бейджі статусів.
- `AppGroupBox` (`GroupBox`) — картка-секція із заголовком (`#F8FAFC` header strip + `ControlTemplate`).

### Типографіка та повідомлення
- `FormTitle` (`TextBlock`) — головний заголовок екрана / вкладки (BrandFont, 26px, AccentBrush).
- `SectionTitle` (`TextBlock`) — заголовок секції (18px, Bold).
- `CardTitle` (`TextBlock`) — заголовок усередині картки (16px, SemiBold).
- `FormSubtitle` (`TextBlock`) — підзаголовок (13px, TextSecondaryBrush).
- `FieldLabel` / `FilterLabel` (`TextBlock`) — підписи над полями вводу й фільтрами (12px).
- `StatCardLabel` / `StatCardValue` / `StatCardSubtext` (`TextBlock`) — тексти всередині KPI-карток.
- `FieldError` (`TextBlock`) — помилка конкретного поля.
- `ErrorMessageText` / `SuccessMessageText` (`TextBlock`) — банери статусу з **тригером автоматичного приховування**, коли текст порожній або `null`.

### Кнопки та інтерактивні елементи
- `PrimaryButton` (`Button`) — основна дія (ControlTemplate + Hover/Pressed/Disabled triggers).
- `SecondaryButton` (`Button`) — другорядна дія / оновлення / скидання.
- `InlineDangerButton` (`Button`) — видалення / небезпечна дія (червоний hover-тригер).
- `MenuItemButton` (`Button`) — рядок швидкого переходу зі стрілкою `›`.
- `FieldTextBox` (`TextBox`) — заокруглене текстове поле з ControlTemplate + hover/focus triggers.
- `FieldPasswordBox` (`PasswordBox`) — заокруглене поле пароля з ControlTemplate + hover/focus triggers.
- `FieldComboBox` (`ComboBox`) — кастомний випадаючий список з ControlTemplate.
- `AppDatePicker` (`DatePicker`) — стилізований вибір дати з українською підказкою.
- `AppCheckBox` (`CheckBox`) — кастомний чекбокс з ControlTemplate та галочкою.
- `AppProgressBar` (`ProgressBar`) — заокруглений прогрес-бар (при `Value="100"` тригер змінює колір на `SuccessBrush`).
- `AppDataGrid` (`DataGrid`) — єдина таблиця з кастомним заголовком, сортуванням і підсвіткою рядків (`#FBEAE5`).

---

## 4. Стандартні відступи та сітка (Layout Grid)

- Зовнішній відступ вкладки: `Margin="24,20"` всередині `<ScrollViewer VerticalScrollBarVisibility="Auto">`, обмеження ширини `MaxWidth="1160"`.
- Відстань між секціями: `Margin="0,0,0,16"`.
- Відстань між картками в `UniformGrid`: `6` px з кожного боку (`Margin="0,0,6,0"` / `Margin="6,0,6,0"` / `Margin="6,0,0,0"`).
- Відстань між колонками в `Grid`: `<ColumnDefinition Width="16" />` або `20`.

---

## 5. Зони відповідальності (0 конфліктів у Git)

| Учасник | Вкладки (`Views/Tabs/`) | Модальні вікна (`Views/`) |
|---|---|---|
| **Назар** | `MainWindow` Shell, `Styles.xaml`, `AnalyticsTabView`, `ProfileRecoveryTabView` | `TrackWorkoutWindow`, `UserProgressWindow`, `MedalsWindow`, `MuscleLoadWindow`, `PersonalRecordsWindow`, `RecoveryWindow`, `StrengthStandardsWindow` (готово) |
| **Софія** | `HomeTabView`, `CalendarTabView` | `CreateTemplateWindow`, `WorkoutTemplatesWindow`, `ExerciseCatalogWindow`, `WorkoutSessionsWindow`, `MicrocyclePlannerWindow`, `ProfileWindow` |
| **Денис** | `LeaderboardTabView` | `LoginWindow`, `RegisterWindow`, `ChangePasswordWindow`, `AccountAffiliationWindow`, `GymModerationWindow`, `GymStandingsWindow`, `DivisionQualificationWindow`, `HeadToHeadComparisonWindow` |
