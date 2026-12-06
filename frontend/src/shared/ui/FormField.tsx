import type { InputHTMLAttributes } from 'react';

interface FormFieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  name: string;
  errors?: string[];
}

export function FormField({ label, name, errors, ...inputProps }: FormFieldProps) {
  const errorId = `${name}-error`;
  const hasError = errors !== undefined && errors.length > 0;

  return (
    <label className="form-field">
      <span className="form-field__label">{label}</span>
      <input
        name={name}
        className={`input ${hasError ? 'input--invalid' : ''}`}
        aria-invalid={hasError}
        aria-describedby={hasError ? errorId : undefined}
        {...inputProps}
      />
      {hasError && (
        <span id={errorId} className="form-field__error">
          {errors.join(' ')}
        </span>
      )}
    </label>
  );
}
