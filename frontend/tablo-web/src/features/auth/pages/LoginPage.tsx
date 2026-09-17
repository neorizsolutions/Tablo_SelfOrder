import React, { useState, useEffect } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { Mail, AlertCircle, ArrowRight } from 'lucide-react';
import { useAuth } from '../hooks/useAuth';
import { Input } from '../../../components/ui/Input';
import { PasswordInput } from '../../../components/ui/PasswordInput';
import { Button } from '../../../components/ui/Button';

export const LoginPage: React.FC = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const { user, login, isAuthenticated, isLoading, error: authError, clearError } = useAuth();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [rememberMe, setRememberMe] = useState(true);
  const [validationError, setValidationError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Redirect if already authenticated
  useEffect(() => {
    if (isAuthenticated && !isLoading && user) {
      let from = (location.state as any)?.from?.pathname;
      if (!from || from === '/dashboard' || from === '/platform/dashboard' || from === '/login') {
        from = user.role === 'PlatformAdmin' ? '/platform/dashboard' : '/dashboard';
      }
      navigate(from, { replace: true });
    }
  }, [isAuthenticated, isLoading, user, navigate, location]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setValidationError(null);
    clearError();

    if (!email.trim()) {
      setValidationError('Please enter your email address.');
      return;
    }

    if (!password) {
      setValidationError('Please enter your password.');
      return;
    }

    setIsSubmitting(true);
    await login({ email: email.trim(), password });
    setIsSubmitting(false);
  };

  return (
    <div className="min-h-screen bg-gray-50 flex flex-col justify-center items-center p-4 sm:p-6 select-none relative overflow-hidden">
      {/* Subtle background glow */}
      <div className="absolute -top-40 -left-40 w-96 h-96 bg-green-500/10 rounded-full blur-3xl pointer-events-none" />
      <div className="absolute -bottom-40 -right-40 w-96 h-96 bg-gray-200/50 rounded-full blur-3xl pointer-events-none" />

      {/* Container */}
      <div className="w-full max-w-md space-y-8 relative z-10">
        {/* Brand Header */}
        <div className="text-center flex flex-col items-center">
          <div className="w-12 h-12 rounded-2xl bg-gradient-to-tr from-green-600 to-green-500 flex items-center justify-center font-black text-white text-2xl shadow-xl shadow-green-500/20 mb-3">
            T
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-gray-900 tracking-tight">
            Welcome to Tablo
          </h1>
          <p className="text-sm text-gray-500 mt-1">
            Restaurant Management System
          </p>
        </div>

        {/* Form Card */}
        <div className="bg-white border border-gray-200 rounded-2xl p-6 sm:p-8 shadow-xl backdrop-blur-md">
          <form onSubmit={handleSubmit} className="space-y-5" noValidate>
            {/* Global Errors Alert */}
            {(validationError || authError) && (
              <div className="p-3.5 rounded-xl bg-red-500/10 border border-red-500/20 flex items-start gap-3 text-red-400 text-xs sm:text-sm animate-in fade-in duration-150">
                <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
                <span>{validationError || authError}</span>
              </div>
            )}

            {/* Email Input */}
            <Input
              label="Email Address"
              type="email"
              placeholder="owner@restaurant.com"
              value={email}
              onChange={e => {
                setEmail(e.target.value);
                if (validationError) setValidationError(null);
                if (authError) clearError();
              }}
              leftIcon={<Mail className="w-4 h-4 text-gray-400" />}
              autoComplete="email"
              autoFocus
              required
            />

            {/* Password Input */}
            <PasswordInput
              label="Password"
              placeholder="••••••••"
              value={password}
              onChange={e => {
                setPassword(e.target.value);
                if (validationError) setValidationError(null);
                if (authError) clearError();
              }}
              autoComplete="current-password"
              required
            />

            {/* Remember Me */}
            <div className="flex items-center justify-between text-xs">
              <label className="flex items-center gap-2 text-gray-500 cursor-pointer hover:text-gray-700">
                <input
                  type="checkbox"
                  checked={rememberMe}
                  onChange={e => setRememberMe(e.target.checked)}
                  className="rounded border-gray-300 bg-white text-green-600 focus:ring-green-500 w-4 h-4"
                />
                <span>Remember this device</span>
              </label>
            </div>

            {/* Submit Button */}
            <Button
              type="submit"
              variant="primary"
              size="lg"
              className="w-full mt-2"
              isLoading={isSubmitting || isLoading}
              rightIcon={<ArrowRight className="w-4 h-4" />}
            >
              Sign In to Tablo
            </Button>
          </form>
        </div>

        {/* Footer info */}
        <p className="text-center text-xs text-gray-400">
          Tablo Restaurant SaaS • Secure Authentication
        </p>
      </div>
    </div>
  );
};
