import { useState, type ChangeEvent, type FormEvent } from 'react';
import { ApiError, getErrorMessage } from '../../shared/api/apiError';

/**
 * Logic chung của form đăng nhập/đăng ký: giữ giá trị, trạng thái gửi, lỗi tổng và lỗi từng field.
 * Tách ra hook để 2 trang chỉ còn phần giao diện.
 */
export function useAuthForm<TValues extends object>(
  initialValues: TValues,
  submit: (values: TValues) => Promise<void>,
) {
  const [values, setValues] = useState(initialValues);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});

  const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
    const { name, value } = event.target;
    setValues((previous) => ({ ...previous, [name]: value }) as TValues);
    setFieldErrors(({ [name]: _removed, ...rest }) => rest);
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (submitting) return; // chống bấm 2 lần

    setSubmitting(true);
    setFormError(null);
    setFieldErrors({});
    try {
      await submit(values);
    } catch (error) {
      if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
        setFieldErrors(error.fieldErrors);
      } else {
        setFormError(getErrorMessage(error));
      }
    } finally {
      setSubmitting(false);
    }
  };

  return { values, submitting, formError, fieldErrors, handleChange, handleSubmit };
}
