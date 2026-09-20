import { useEffect, useState } from 'react';
import { AppRouter } from './app/router/AppRouter';
import { authStorage } from './services/storage/authStorage';

function App() {
  const [isBlocked, setIsBlocked] = useState(false);

  useEffect(() => {
    const handleBlocked = () => setIsBlocked(true);
    window.addEventListener('account-blocked', handleBlocked);
    return () => window.removeEventListener('account-blocked', handleBlocked);
  }, []);

  return (
    <>
      <AppRouter />
      
      {isBlocked && (
        <div className="fixed inset-0 bg-red-900/95 flex flex-col items-center justify-center z-[9999] px-4 text-center">
          <div className="bg-white p-8 rounded-2xl max-w-md shadow-2xl space-y-6">
            <div className="w-16 h-16 bg-red-100 text-red-600 rounded-full flex items-center justify-center mx-auto">
              <svg xmlns="http://www.w3.org/2000/svg" className="h-8 w-8" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 15v2m0 0v2m0-2h2m-2 0H10M12 9V7m0 2a2 2 0 100 4 2 2 0 000-4zm-8 8a8 8 0 1116 0 8 8 0 01-16 0z" />
              </svg>
            </div>
            <h2 className="text-2xl font-bold text-gray-900">Access Blocked</h2>
            <p className="text-gray-600">
              Your account access has been blocked by the platform administrator. You currently do not have permission to access the operational dashboard.
            </p>
            <p className="text-sm text-gray-500">
              Please contact support or your platform administrator to restore access.
            </p>
            <button
              onClick={() => {
                authStorage.clearTokens();
                window.location.href = '/login';
              }}
              className="w-full bg-red-600 hover:bg-red-700 text-white font-bold py-3 px-4 rounded-xl transition-colors cursor-pointer"
            >
              Log Out
            </button>
          </div>
        </div>
      )}
    </>
  );
}

export default App;
