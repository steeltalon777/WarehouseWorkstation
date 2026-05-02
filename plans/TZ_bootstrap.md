# TЗ: Редизайн окна входа и Bootstrap (Phase 6)

## Текущее состояние

Окно входа показывает список пользователей из локальной БД (`ListBox`). Пользователь выбирает профиль, затем (опционально) вводит пароль. Это неправильно — должно быть поле для ручного ввода логина/пароля + доступ к Bootstrap-мастеру.

**Проблемы:**
1. Нет поля для ввода логина вручную — только выбор из списка
2. Кнопка «Войти» неактивна (требует выбора из списка, который пуст при первом запуске)
3. Нет кнопки для перехода в Bootstrap Wizard из окна входа
4. Аутентификация идёт по `Guid userId`, а не по username

---

## Целевое поведение

```
┌──────────────────────────────────────────┐
│         WarehouseAI Workstation          │
│                                          │
│   Логин:   [________________]            │
│   Пароль:  [________________]            │
│                                          │
│   Сообщение об ошибке (если есть)        │
│                                          │
│   [     Войти     ]                      │
│                                          │
│   [   Bootstrap    ]  (мелкая кнопка)     │
│                                          │
└──────────────────────────────────────────┘
```

1. **Поле Логин** — ручной ввод username
2. **Поле Пароль** — ручной ввод, всегда видно
3. **Кнопка Войти** — аутентификация по username+password из локальной БД
4. **Кнопка Bootstrap** — запускает Bootstrap Wizard с режимом `isReBootstrap: true`

---

## Task 1: Новый LoginViewModel

**Файл:** `src/WarehouseAIWorkstation.Presentation/ViewModels/Login/LoginViewModel.cs` — **полная перезапись**

### Свойства
| Свойство | Тип | Назначение |
|----------|-----|------------|
| `Username` | `string` | Введённый логин |
| `Password` | `string` | Введённый пароль |
| `ErrorMessage` | `string` | Сообщение об ошибке |
| `IsLoggingIn` | `bool` | Идёт ли процесс входа |
| `WindowTitle` | `string` | Заголовок окна |

### Команды
| Команда | Метод | Логика |
|---------|-------|--------|
| `LoginCommand` | `LoginAsync()` | 1. Валидация: логин и пароль не пустые<br>2. `ILoginService.LoginByUsernameAsync(username, password)` <br>3. При успехе → `CloseRequested?.Invoke(true)` <br>4. При ошибке → `ErrorMessage = ...` |
| `OpenBootstrapCommand` | `OpenBootstrapAsync()` | 1. Закрывает окно входа с `CloseRequested?.Invoke(false)` <br>2. Вызывает `_bootstrapLauncher.LaunchAsync(isReBootstrap: true)` <br>3. Если bootstrap успешен → открывает окно входа заново |
| `CancelCommand` | `Cancel()` | `CloseRequested?.Invoke(false)` |

### Конструктор
```csharp
public LoginViewModel(
    ILoginService loginService,
    IBootstrapWizardLauncher bootstrapLauncher,
    ILogger logger)
```

### CanLogin
- Активна, если `!IsLoggingIn && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password)`

---

## Task 2: Новый LoginView.xaml

**Файл:** `src/WarehouseAIWorkstation.Presentation/Views/Login/LoginView.xaml` — **полная перезапись**

```xml
<UserControl ...>
  <Border Padding="40" Background="{StaticResource BrushBgPanelAlt}" CornerRadius="12"
          HorizontalAlignment="Center" VerticalAlignment="Center" MinWidth="380" MaxWidth="480">
    <StackPanel>
      <!-- Заголовок -->
      <TextBlock Text="{x:Static resources:UiStrings.Login_Title}" FontSize="24" FontWeight="Bold"
                 HorizontalAlignment="Center" Margin="0,0,0,24" />

      <!-- Поле логина -->
      <TextBlock Text="Логин" FontWeight="SemiBold" Margin="0,0,0,4" />
      <TextBox Text="{Binding Username, UpdateSourceTrigger=PropertyChanged}"
               Margin="0,0,0,12" />

      <!-- Поле пароля -->
      <TextBlock Text="Пароль" FontWeight="SemiBold" Margin="0,0,0,4" />
      <PasswordBox x:Name="PasswordBox" Margin="0,0,0,16"
                   resources:PasswordBoxAssistant.BindPassword="True"
                   resources:PasswordBoxAssistant.BoundPassword="{Binding Password, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />

      <!-- Ошибка -->
      <TextBlock Text="{Binding ErrorMessage}" Foreground="Tomato" TextWrapping="Wrap"
                 Margin="0,0,0,16"
                 Visibility="{Binding ErrorMessage, Converter={StaticResource EmptyToVisibilityConverter}}" />

      <!-- Кнопка Войти -->
      <Button Content="Войти" Command="{Binding LoginCommand}"
              MinWidth="140" Margin="0,0,0,8"
              IsDefault="True" HorizontalAlignment="Center" />

      <!-- Кнопка Bootstrap -->
      <Button Content="Bootstrap" Command="{Binding OpenBootstrapCommand}"
              Style="{StaticResource LinkButtonStyle}"
              FontSize="11" HorizontalAlignment="Center" />
    </StackPanel>
  </Border>
</UserControl>
```

---

## Task 3: ILoginService — добавить метод LoginByUsernameAsync

**Файл:** `src/WarehouseAIWorkstation.Application/Contracts/ILoginService.cs`

### Новый метод
```csharp
Task<LoginResult> LoginByUsernameAsync(string username, string password, CancellationToken ct = default);
```

### Реализация в LoginService
```csharp
public async Task<LoginResult> LoginByUsernameAsync(string username, string password, CancellationToken ct = default)
{
    // 1. Поиск пользователя по username
    var userResult = await _localUserStore.GetByUsernameAsync(username, ct);
    if (!userResult.IsSuccess || userResult.Value is null)
        return LoginResult.Failure("Пользователь не найден", "login_user_not_found");

    var user = userResult.Value;
    if (!user.IsActive)
        return LoginResult.Failure("Пользователь не активен", "login_user_inactive");

    // 2. Проверить пароль
    if (!user.HasLocalPassword)
        return LoginResult.Failure("У пользователя не установлен пароль", "login_no_password");

    var hashResult = await _secretStore.GetAsync($"local_user_password_hash_{user.LocalUserId}", ct);
    if (!hashResult.IsSuccess || string.IsNullOrWhiteSpace(hashResult.Value))
        return LoginResult.Failure("Хеш пароля отсутствует", "login_password_hash_missing");

    if (!_passwordHashService.Verify(password, hashResult.Value))
        return LoginResult.Failure("Неверный пароль", "login_password_invalid");

    // 3. Загрузить binding и обновить auth context (как в LoginAsync)
    var bindingResult = await _localUserStore.GetBindingAsync(user.LocalUserId, ct);
    // ... та же логика, что и в LoginAsync начиная с шага 3 ...
    // 4. Refresh auth context
    // 5. Сохранить binding
    // 6. Обновить LastLoginAt
    // 7. Создать сессию

    return LoginResult.Success(session);
}
```

**Примечание:** Существующий метод `LoginAsync(Guid userId, string? password, ...)` оставить без изменений для обратной совместимости.

---

## Task 4: BootstrapButton + LinkButtonStyle

### 4.1: Новый стиль LinkButton
**Файл:** `src/WarehouseAIWorkstation.Presentation/Styles/Theme.xaml`

Добавить стиль кнопки-ссылки:
```xml
<Style x:Key="LinkButtonStyle" TargetType="Button">
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="BorderBrush" Value="Transparent" />
    <Setter Property="Foreground" Value="{StaticResource BrushAccent}" />
    <Setter Property="Cursor" Value="Hand" />
    <Setter Property="TextDecorations" Value="Underline" />
    <Setter Property="Padding" Value="4,2" />
    <Setter Property="Margin" Value="4" />
    <Style.Triggers>
        <Trigger Property="IsMouseOver" Value="True">
            <Setter Property="Foreground" Value="{StaticResource BrushFgStrong}" />
        </Trigger>
    </Style.Triggers>
</Style>
```

### 4.2: UiStrings
**Файл:** `src/WarehouseAIWorkstation.Presentation/Resources/UiStrings.cs`

Добавить константы:
```csharp
public const string Login_Username = "Логин";
public const string Login_Password = "Пароль";
public const string Login_LoginButton = "Войти";
public const string Login_BootstrapButton = "Bootstrap";
public const string Login_Error_EmptyFields = "Введите логин и пароль";
```

---

## Task 5: Обновить BootstrapLoginLauncher

**Файл:** `src/WarehouseAIWorkstation.App/Bootstrap/BootstrapLoginLauncher.cs`

Текущий код уже правильный (после исправления .Content), но в новой схеме нужно обрабатывать сценарий «bootstrap из окна входа»:

```csharp
public async Task<bool> LaunchAsync(CancellationToken ct = default)
{
    var window = new LoginWindow();
    var viewModel = _serviceProvider.GetRequiredService<LoginViewModel>();

    window.LoginContent.Content = new LoginView { DataContext = viewModel };

    bool? dialogResult = null;

    void HandleClose(bool result)
    {
        if (!window.Dispatcher.CheckAccess())
        {
            window.Dispatcher.Invoke(() => HandleClose(result));
            return;
        }
        dialogResult = result;
        window.DialogResult = result;
        window.Close();
    }

    viewModel.CloseRequested += HandleClose;

    try
    {
        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != window);
        if (owner is not null) window.Owner = owner;

        window.ShowDialog();
        return dialogResult == true;
    }
    finally
    {
        viewModel.CloseRequested -= HandleClose;
    }
}
```

---

## Task 6: Обновить DI-регистрацию

**Файл:** `src/WarehouseAIWorkstation.App/Bootstrap/ServiceCollectionExtensions.cs`

Убедиться, что `LoginViewModel` регистрируется с новым конструктором:

```csharp
services.AddTransient<LoginViewModel>();
```

`IBootstrapWizardLauncher` уже зарегистрирован — дополнительных регистраций не требуется.

---

## Task 7: Обновить acceptance-тесты

**Файлы:**
- `tests/WarehouseAIWorkstation.UnitTests/LoginServiceTests.cs` — добавить `LoginByUsername_*` тесты
- Новый файл `tests/WarehouseAIWorkstation.UnitTests/ViewModels/LoginViewModelTests.cs`

### LoginServiceTests — новые кейсы
| Тест | Описание |
|------|----------|
| `LoginByUsername_ValidCredentials_ReturnsSuccess` | Правильный логин+пароль → успех |
| `LoginByUsername_UserNotFound_ReturnsFailure` | Несуществующий пользователь → ошибка |
| `LoginByUsername_WrongPassword_ReturnsFailure` | Неверный пароль → ошибка |
| `LoginByUsername_NoPasswordSet_ReturnsFailure` | У пользователя нет пароля → ошибка |

### LoginViewModelTests — новые кейсы
| Тест | Описание |
|------|----------|
| `Constructor_SetsCorrectTitle` | Заголовок окна |
| `LoginCommand_EmptyFields_ShowsError` | Пустые поля → сообщение |
| `LoginCommand_Success_ClosesWindow` | Успешный вход → CloseRequested(true) |
| `LoginCommand_Failure_ShowsError` | Ошибка → ErrorMessage заполнено |
| `CancelCommand_ClosesWindow` | Отмена → CloseRequested(false) |
| `CanLogin_FalseWhenFieldsEmpty` | Кнопка неактивна при пустых полях |
| `CanLogin_TrueWhenFieldsFilled` | Кнопка активна при заполненных полях |

---

## Task 8: Удалить устаревший код

1. Удалить класс `LocalUserListItem` из `LoginViewModel.cs`
2. Удалить свойства `AvailableUsers`, `SelectedUser`, `ShowPasswordHint` из LoginViewModel
3. Удалить метод `InitializeAsync()` из LoginViewModel

---

## Порядок выполнения

```
Task 2  → Новый LoginView.xaml          (перезапись XAML)
Task 1  → Новый LoginViewModel           (перезапись VM)
Task 3  → ILoginService.LoginByUsername + реализация
Task 4  → LinkButtonStyle + UiStrings
Task 5  → BootstrapLoginLauncher          (обновление)
Task 6  → DI-регистрация                 (проверка)
Task 7  → Тесты                          (LoginViewModel, LoginService)
Task 8  → Cleanup (удалить старый код)
```

---

## Критерии приёмки

1. Окно входа показывает поля Логин и Пароль (всегда), кнопку Войти, кнопку Bootstrap
2. Кнопка Войти неактивна при пустых полях, активна при заполненных
3. При вводе правильного логина+пароля — основной Shell открывается
4. При неверном пароле — сообщение «Неверный пароль» под полями
5. При несуществующем пользователе — сообщение «Пользователь не найден»
6. Кнопка Bootstrap открывает Bootstrap Wizard с режимом пере-настройки
7. После успешного Bootstrap — окно входа снова активно
8. Build: 0 errors, 0 warnings
9. Все unit-тесты проходят
