using DevExpress.XtraEditors;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Kullanıcı kimlik doğrulama ve giriş penceresi.
/// 5 hatalı denemede kısa süreli bekletme (kilitleme) uygular.
/// </summary>
public partial class LoginForm : XtraForm
{
    private const int MaxFailedAttempts = 5;
    private const int LockoutSeconds = 15;

    private readonly IAuthService _authService;
    private readonly System.Windows.Forms.Timer _lockoutTimer;
    private int _failedAttempts;
    private int _remainingLockoutSeconds;

    public LoginForm(IAuthService authService)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        InitializeComponent();

        _lockoutTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _lockoutTimer.Tick += LockoutTimer_Tick;

        RegisterEvents();
    }

    private void RegisterEvents()
    {
        btnLogin.Click += async (_, _) => await AttemptLoginAsync();
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        txtPassword.ButtonClick += (_, _) => TogglePasswordVisibility();
        FormClosed += (_, _) => _lockoutTimer.Stop();
    }

    private void TogglePasswordVisibility()
    {
        bool isHidden = txtPassword.Properties.UseSystemPasswordChar;
        txtPassword.Properties.UseSystemPasswordChar = !isHidden;
        txtPassword.Properties.Buttons[0].Caption = isHidden ? "Gizle" : "Göster";
    }

    private async Task AttemptLoginAsync()
    {
        if (_remainingLockoutSeconds > 0)
        {
            return;
        }

        lblError.Visible = false;
        btnLogin.Enabled = false;
        Cursor = Cursors.WaitCursor;

        try
        {
            var request = new LoginRequestDto(txtUsername.Text, txtPassword.Text);
            var response = await _authService.LoginAsync(request);

            if (response.Success)
            {
                _failedAttempts = 0;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            RegisterFailedAttempt(response.Message);
        }
        catch (BusinessException ex)
        {
            RegisterFailedAttempt(ex.Message);
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Giriş işlemi sırasında hata oluştu.");
        }
        finally
        {
            Cursor = Cursors.Default;
            if (_remainingLockoutSeconds <= 0)
            {
                btnLogin.Enabled = true;
            }
        }
    }

    private void RegisterFailedAttempt(string message)
    {
        _failedAttempts++;
        if (_failedAttempts >= MaxFailedAttempts)
        {
            _remainingLockoutSeconds = LockoutSeconds;
            btnLogin.Enabled = false;
            ShowErrorMessage($"Çok fazla hatalı deneme yaptınız. Lütfen {_remainingLockoutSeconds} saniye bekleyin.");
            _lockoutTimer.Start();
            return;
        }

        int remaining = MaxFailedAttempts - _failedAttempts;
        ShowErrorMessage($"{message} (Kalan deneme hakkı: {remaining})");
        txtPassword.Focus();
        txtPassword.SelectAll();
    }

    private void LockoutTimer_Tick(object? sender, EventArgs e)
    {
        _remainingLockoutSeconds--;
        if (_remainingLockoutSeconds > 0)
        {
            ShowErrorMessage($"Çok fazla hatalı deneme yaptınız. Lütfen {_remainingLockoutSeconds} saniye bekleyin.");
            return;
        }

        _lockoutTimer.Stop();
        _failedAttempts = 0;
        lblError.Visible = false;
        btnLogin.Enabled = true;
        txtPassword.Focus();
    }

    private void ShowErrorMessage(string message)
    {
        lblError.Text = message;
        lblError.Visible = true;
    }
}
