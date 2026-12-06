import { Link } from 'react-router';
import { FormField } from '../../shared/ui/FormField';
import { useAuth } from './AuthContext';
import { AuthLayout } from './AuthLayout';
import { useAuthForm } from './useAuthForm';

export function LoginPage() {
  const { login } = useAuth();
  const { values, submitting, formError, fieldErrors, handleChange, handleSubmit } = useAuthForm(
    { usernameOrEmail: '', password: '' },
    login,
  );

  return (
    <AuthLayout
      title="Đăng nhập"
      footer={
        <>
          Chưa có tài khoản? <Link to="/register">Đăng ký</Link>
        </>
      }
    >
      <form className="auth-form" onSubmit={handleSubmit} noValidate>
        <FormField
          label="Tên đăng nhập hoặc email"
          name="usernameOrEmail"
          autoComplete="username"
          autoFocus
          value={values.usernameOrEmail}
          onChange={handleChange}
          errors={fieldErrors.usernameOrEmail}
        />
        <FormField
          label="Mật khẩu"
          name="password"
          type="password"
          autoComplete="current-password"
          value={values.password}
          onChange={handleChange}
          errors={fieldErrors.password}
        />
        {formError && <p className="alert alert--error">{formError}</p>}
        <button type="submit" className="button button--primary" disabled={submitting}>
          {submitting ? 'Đang đăng nhập...' : 'Đăng nhập'}
        </button>
      </form>
    </AuthLayout>
  );
}
