namespace SantiyeYS.Business.Validators;

/// <summary>
/// T.C. Kimlik Numarası resmi doğrulama algoritmasını uygulayan yardımcı sınıf.
/// </summary>
public static class TurkishIdentityValidator
{
    /// <summary>
    /// Verilen T.C. Kimlik Numarasının 11 hane ve resmi sağlama kurallarına uygun olup olmadığını kontrol eder.
    /// </summary>
    public static bool IsValid(string? identityNumber)
    {
        if (string.IsNullOrWhiteSpace(identityNumber))
        {
            return false;
        }

        string trimmed = identityNumber.Trim();
        if (trimmed.Length != 11 || trimmed[0] == '0')
        {
            return false;
        }

        int[] digits = new int[11];
        for (int i = 0; i < 11; i++)
        {
            if (!char.IsDigit(trimmed[i]))
            {
                return false;
            }
            digits[i] = trimmed[i] - '0';
        }

        int oddSum = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        int evenSum = digits[1] + digits[3] + digits[5] + digits[7];

        int tenthDigit = ((oddSum * 7 - evenSum) % 10 + 10) % 10;
        if (digits[9] != tenthDigit)
        {
            return false;
        }

        int firstTenSum = 0;
        for (int i = 0; i < 10; i++)
        {
            firstTenSum += digits[i];
        }

        int eleventhDigit = firstTenSum % 10;
        return digits[10] == eleventhDigit;
    }
}
