import {
  useEffect,
  useState,
  useCallback,
  useRef,
  type ReactNode,
} from "react";
import { type InternalAxiosRequestConfig } from "axios";
import type { UserDto } from "../dtos/auth/UserDto";
import * as authService from "../services/authService";
import { apiClient } from "../services/apiClient";
import { AuthContext } from "./useAuth";

type RetryableRequestConfig = InternalAxiosRequestConfig & {
  _retry?: boolean;
};

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserDto | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  const tokenRef = useRef<string | null>(null);
  const isRefreshingRef = useRef(false);
  const refreshSubscribersRef = useRef<((newToken: string | null) => void)[]>([]);

  useEffect(() => {
    tokenRef.current = token;
  }, [token]);

  const onRefreshed = useCallback((newToken: string | null) => {
    refreshSubscribersRef.current.forEach((cb) => cb(newToken));
    refreshSubscribersRef.current = [];
  }, []);

  const refreshToken = useCallback(async (): Promise<string | null> => {
    try {
      const res = await authService.refresh();
      tokenRef.current = res.accessToken;
      setToken(res.accessToken);
      setUser(res.user);
      return res.accessToken;
    } catch {
      tokenRef.current = null;
      setToken(null);
      setUser(null);
      return null;
    }
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const res = await authService.login({ email, password });
    tokenRef.current = res.accessToken;
    setToken(res.accessToken);
    setUser(res.user);
  }, []);

  const register = useCallback(
    async (
      email: string,
      password: string,
      firstName?: string,
      lastName?: string,
    ) => {
      const res = await authService.register({
        email,
        password,
        firstName,
        lastName,
      });
      tokenRef.current = res.accessToken;
      setToken(res.accessToken);
      setUser(res.user);
    },
    [],
  );

  const logout = useCallback(async () => {
    try {
      await authService.logout();
    } finally {
      tokenRef.current = null;
      setToken(null);
      setUser(null);
    }
  }, []);

  useEffect(() => {
    const requestInterceptor = apiClient.interceptors.request.use(
      (config: InternalAxiosRequestConfig) => {
        const currentToken = tokenRef.current;
        const url = config.url ?? "";
        if (
          currentToken &&
          !url.includes("/api/public/") &&
          !url.includes("/api/board-access/") &&
          !config.headers.Authorization
        ) {
          config.headers.Authorization = `Bearer ${currentToken}`;
        }
        return config;
      },
      (error) => Promise.reject(error),
    );

    const responseInterceptor = apiClient.interceptors.response.use(
      (response) => response,
      async (error) => {
        const originalRequest = error.config as RetryableRequestConfig | undefined;
        const url = originalRequest?.url ?? "";

        if (
          !originalRequest ||
          url.includes("/api/auth/") ||
          url.includes("/api/public/") ||
          url.includes("/api/board-access/") ||
          originalRequest._retry
        ) {
          return Promise.reject(error);
        }

        if (error.response?.status === 401) {
          if (isRefreshingRef.current) {
            return new Promise((resolve, reject) => {
              refreshSubscribersRef.current.push((newToken) => {
                if (newToken) {
                  originalRequest.headers.Authorization = `Bearer ${newToken}`;
                  resolve(apiClient(originalRequest));
                } else {
                  reject(error);
                }
              });
            });
          }

          originalRequest._retry = true;
          isRefreshingRef.current = true;

          try {
            const newToken = await refreshToken();
            isRefreshingRef.current = false;
            onRefreshed(newToken);

            if (newToken) {
              originalRequest.headers.Authorization = `Bearer ${newToken}`;
              return apiClient(originalRequest);
            }
          } catch (refreshErr) {
            isRefreshingRef.current = false;
            onRefreshed(null);
            return Promise.reject(refreshErr);
          }
        }

        return Promise.reject(error);
      },
    );

    return () => {
      apiClient.interceptors.request.eject(requestInterceptor);
      apiClient.interceptors.response.eject(responseInterceptor);
    };
  }, [refreshToken, onRefreshed]);

  useEffect(() => {
    let isMounted = true;

    const initializeAuth = async () => {
      try {
        const res = await authService.refresh();
        if (isMounted) {
          tokenRef.current = res.accessToken;
          setToken(res.accessToken);
          setUser(res.user);
        }
      } catch {
        if (isMounted) {
          tokenRef.current = null;
          setToken(null);
          setUser(null);
        }
      } finally {
        if (isMounted) {
          setIsLoading(false);
        }
      }
    };

    void initializeAuth();

    return () => {
      isMounted = false;
    };
  }, []);

  const value = {
    user,
    token,
    isAuthenticated: !!user,
    isLoading,
    login,
    register,
    logout,
    refreshToken,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
