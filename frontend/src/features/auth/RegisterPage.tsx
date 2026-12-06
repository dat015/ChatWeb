import { Link } from 'react-router';
import { FormField } from '../../shared/ui/FormField';
import { useAuth } from './AuthContext';
import { AuthLayout } from './AuthLayout';
import { useAuthForm } from './useAuthForm';

export function RegisterPage() {
  const { register } = useAuth();
  const { values, submitting, formError, fieldErrors, handleChange, handleSubmit } = useAuthForm(
    { displayName: '', username: '', email: '', password: '' },
    register,
  );

  return (
    <AuthLayout
      title="Tạo tài khoản"
      footer={
        <>
          Đã có tài khoản? <Link to="/login">Đăng nhập</Link>
        </>
      }
    >
      <form className="auth-form" onSubmit={handleSubmit} noValidate>
        <FormField
          label="Tên hiển thị"
          name="displayName"
          autoComplete="name"
          autoFocus
          value={values.displayName}
          onChange={handleChange}
          errors={fieldErrors.displayName}
        />
        <FormField
          label="Tên đăng nhập"
          name="username"
          autoComplete="username"
          placeholder="vd: thanh.dat"
          value={values.username}
          onChange={handleChange}
          errors={fieldErrors.username}
        />
        <FormField
          label="Email"
          name="email"
          type="email"
          autoComplete="email"
          value={values.email}
          onChange={handleChange}
          errors={fieldErrors.email}
        />
        <FormField
          label="Mật khẩu"
          name="password"
          type="password"
          autoComplete="new-password"
          placeholder="Ít nhất 8 ký tự, có chữ và số"
          value={values.password}
          onChange={handleChange}
          errors={fieldErrors.password}
        />
        {formError && <p className="alert alert--error">{formError}</p>}
        <button type="submit" className="button button--primary" disabled={submitting}>
          {submitting ? 'Đang tạo tài khoản...' : 'Đăng ký'}
        </button>
      </form>
    </AuthLayout>
  );
}
