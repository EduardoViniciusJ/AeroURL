import { HttpErrorResponse } from '@angular/common/http';

// The API answers in English with fixed texts (never the input). Known ones are shown in Portuguese;
// anything else gets a generic message, so nothing unexpected from the server reaches the screen.
const KNOWN_DETAILS: Record<string, string> = {
  'The URL is required.': 'Cole uma URL para encurtar.',
  'The URL must be a complete address, such as https://example.com/page.':
    'Use um endereço completo, como https://exemplo.com/pagina.',
  'Only http and https addresses are accepted.': 'Só endereços http e https são aceitos.',
  'Addresses with a user name or password are not accepted.':
    'Endereços com usuário ou senha não são aceitos.',
  'Local and private network addresses are not accepted.':
    'Endereços locais ou de rede privada não são aceitos.',
  'Links to this shortener are not accepted.': 'Esse link já é do AeroURL.',
};

export function apiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Algo deu errado. Tente de novo.';
  }

  switch (error.status) {
    case 0:
      return 'Sem conexão com o servidor. Confira a sua internet e tente de novo.';
    case 400:
      return KNOWN_DETAILS[detailOf(error)] ?? 'Essa URL não é válida.';
    case 401:
      return 'Sua sessão terminou. Entre de novo.';
    case 403:
      return 'Não foi possível confirmar o pedido. Recarregue a página e tente de novo.';
    case 404:
      return 'Esse link não existe mais.';
    case 429:
      return tooManyRequests(error);
    default:
      return 'O serviço está indisponível agora. Tente de novo em instantes.';
  }
}

function detailOf(error: HttpErrorResponse): string {
  const body: unknown = error.error;

  if (typeof body === 'object' && body !== null && 'detail' in body) {
    const detail = (body as { detail: unknown }).detail;

    return typeof detail === 'string' ? detail : '';
  }

  return '';
}

function tooManyRequests(error: HttpErrorResponse): string {
  const seconds = Number(error.headers?.get('Retry-After'));

  if (Number.isFinite(seconds) && seconds > 0) {
    const minutes = Math.ceil(seconds / 60);
    const wait = seconds < 60 ? `${seconds} s` : `${minutes} min`;

    return `Muitos links em pouco tempo. Tente de novo em ${wait}.`;
  }

  return 'Muitos links em pouco tempo. Espere um pouco e tente de novo.';
}
