import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import './index.css';
import App from './App.jsx';

const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            // Payroll reference data changes rarely; refetching on every window
            // focus would be noise, not freshness.
            refetchOnWindowFocus: false,
            staleTime: 30_000,
            retry: (failureCount, error) =>
                error?.status !== 401 && error?.status !== 403 && failureCount < 2
        }
    }
});

createRoot(document.getElementById('root')).render(
    <StrictMode>
        <QueryClientProvider client={queryClient}>
            <App />
        </QueryClientProvider>
    </StrictMode>
);
