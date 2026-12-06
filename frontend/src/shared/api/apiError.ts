/** Lỗi từ API, đọc từ ProblemDetails mà backend trả về. */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string | undefined;
  /** Lỗi theo từng field, key là tên field camelCase (vd: "username"). */
  readonly fieldErrors: Record<string, string[]>;

  constructor(status: number, message: string, code?: string, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
  }

  static async fromResponse(response: Response): Promise<ApiError> {
    try {
      const problem = (await response.json()) as { title?: string; code?: string; errors?: Record<string, string[]> };
      return new ApiError(response.status, problem.title ?? defaultMessage(response.status), problem.code, problem.errors);
    } catch {
      return new ApiError(response.status, defaultMessage(response.status));
    }
  }
}

function defaultMessage(status: number): string {
  if (status === 429) return 'Bạn thao tác quá nhanh, vui lòng thử lại sau giây lát.';
  if (status >= 500) return 'Máy chủ đang gặp sự cố, vui lòng thử lại sau.';
  return 'Yêu cầu không thành công.';
}

const HUB_ERROR_PREFIX = 'HubException: ';

/** Lấy thông báo lỗi thân thiện từ bất kỳ lỗi nào (fetch, ApiError, SignalR). */
export function getErrorMessage(error: unknown): string {
  if (!(error instanceof Error)) return 'Đã có lỗi xảy ra.';

  // SignalR bọc message của HubException: "An unexpected error occurred invoking 'X' ... HubException: <message>"
  const hubIndex = error.message.indexOf(HUB_ERROR_PREFIX);
  if (hubIndex >= 0) return error.message.slice(hubIndex + HUB_ERROR_PREFIX.length);

  if (error instanceof TypeError) return 'Không kết nối được tới máy chủ.';
  return error.message;
}
