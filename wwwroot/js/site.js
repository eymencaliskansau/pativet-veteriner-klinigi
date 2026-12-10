// Türkçe kültürde virgül ve nokta ile ondalık sayı doğrulaması
if (window.jQuery && window.jQuery.validator) {
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[.,]\d+)?$/.test(value.trim());
    };

    $.validator.methods.range = function (value, element, param) {
        var normalized = value.trim().replace(",", ".");
        var num = parseFloat(normalized);
        return this.optional(element) || (!isNaN(num) && num >= parseFloat(param[0]) && num <= parseFloat(param[1]));
    };
}

// Kullanıcı tr-TR kültürde nokta (ör. 4.2) girerse sunucuda 42 olmaması için virgüle çevir
document.addEventListener("submit", function (e) {
    const form = e.target;
    if (!(form instanceof HTMLFormElement)) return;
    form.querySelectorAll('input[data-val-number], input[inputmode="decimal"]').forEach(function (input) {
        const val = input.value.trim();
        if (/^\d+\.\d+$/.test(val)) {
            input.value = val.replace(".", ",");
        }
    });
});
